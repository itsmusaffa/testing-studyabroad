using System.Net;
using System.Text.Json;

namespace StudyAbroadSystem.Services;

// Not wired to a controller or payment state. A match is not a payment or fulfilment action.
public enum SandboxValidationResult { Matches, Rejected, Review, Unavailable }

public sealed class SandboxOrderValidator : IDisposable
{
    private const string ValidationEndpoint = "https://sandbox.sslcommerz.com/validator/api/validationserverAPI.php";
    private const int MaxResponseBytes = 65536;
    private static readonly string[] OptionalComparisonFields = ["currency", "amount", "store_id"];
    private readonly HttpClient client;

    // Handler injection is for isolated tests. Application wiring must not accept a handler or endpoint from a request.
    public SandboxOrderValidator(HttpMessageHandler? handler = null)
    {
        client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false })
        { Timeout = TimeSpan.FromSeconds(10) };
    }

    public async Task<SandboxValidationResult> ValidateAsync(string? storeId, string? storePassword, string? validationId,
        string? expectedTransactionId, long expectedPaisa, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storeId) || storeId.Length > 30 || string.IsNullOrWhiteSpace(storePassword) || storePassword.Length > 30 ||
            !SafeId(validationId, 50) || !SafeId(expectedTransactionId, 30) || expectedPaisa is < 1000 or > 50_000_000)
            return SandboxValidationResult.Rejected;

        // SSLCommerz requires credentials in the query. Never log the URI, request, response or exception;
        // review/disable HTTP diagnostics and proxy access logs before any future integration.
        var uri = ValidationEndpoint + "?val_id=" + Uri.EscapeDataString(validationId!) + "&store_id=" + Uri.EscapeDataString(storeId) +
            "&store_passwd=" + Uri.EscapeDataString(storePassword) + "&format=json&v=1";
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            // Redirects are not followed by the default handler; no alternate provider host is accepted.
            if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength > MaxResponseBytes) return SandboxValidationResult.Unavailable;
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            var bytes = new byte[MaxResponseBytes + 1];
            var total = 0;
            while (total < bytes.Length)
            {
                var read = await stream.ReadAsync(bytes.AsMemory(total, bytes.Length - total), deadline.Token);
                if (read == 0) break;
                total += read;
            }
            if (total > MaxResponseBytes) return SandboxValidationResult.Unavailable;
            return CompareResponse(bytes.AsMemory(0, total), validationId!, expectedTransactionId!, storeId, expectedPaisa);
        }
        catch (HttpRequestException) { return SandboxValidationResult.Unavailable; }
        catch (IOException) { return SandboxValidationResult.Unavailable; }
        catch (OperationCanceledException) { return SandboxValidationResult.Unavailable; }
    }

    private static bool SafeId(string? value, int max) => !string.IsNullOrEmpty(value) && value.Length <= max &&
        value.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_');

    private static SandboxValidationResult CompareResponse(ReadOnlyMemory<byte> json, string validationId, string transactionId, string storeId, long paisa)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return SandboxValidationResult.Rejected;
            // Case variants of a field are ambiguous across JSON consumers. Required
            // names below remain exact and case-sensitive.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in root.EnumerateObject())
            {
                if (!names.Add(property.Name)) return SandboxValidationResult.Rejected;
                // Optional fields must not silently disappear because their spelling
                // differs only by case. The provider contract remains unverified.
                foreach (var optional in OptionalComparisonFields)
                    if (string.Equals(property.Name, optional, StringComparison.OrdinalIgnoreCase) && property.Name != optional)
                        return SandboxValidationResult.Rejected;
            }
            if (!Text(root, "status", out var status) || (status != "VALID" && status != "VALIDATED") ||
                !Text(root, "tran_id", out var actualTransaction) || actualTransaction != transactionId ||
                !Text(root, "val_id", out var actualValidation) || actualValidation != validationId ||
                !Text(root, "currency_type", out var currency) || currency != "BDT" ||
                !AmountPaisa(root, "currency_amount", out var parsed) || parsed != paisa)
                return SandboxValidationResult.Rejected;
            // If the provider also returns alternate BDT amount/currency or store fields,
            // inconsistent values must not be ignored.
            if ((root.TryGetProperty("currency", out _) && (!Text(root, "currency", out var baseCurrency) || baseCurrency != "BDT")) ||
                (root.TryGetProperty("amount", out _) && (!AmountPaisa(root, "amount", out var baseParsed) || baseParsed != paisa)) ||
                (root.TryGetProperty("store_id", out _) && (!Text(root, "store_id", out var actualStore) || actualStore != storeId)))
                return SandboxValidationResult.Rejected;
            if (!LowRisk(root)) return SandboxValidationResult.Review;
            return SandboxValidationResult.Matches;
        }
        catch (JsonException) { return SandboxValidationResult.Rejected; }
    }

    // Compare exact integer paisa; decimal conversion can round long fractional inputs.
    // Accept non-negative plain decimal numbers or strings, with only zero digits
    // beyond two fractional places. Exponents and other formats are rejected until
    // the provider contract and behavior are independently verified.
    private static bool AmountPaisa(JsonElement root, string name, out long value)
    {
        value = 0;
        if (!root.TryGetProperty(name, out var element)) return false;
        var text = element.ValueKind switch
        {
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.String => element.GetString(),
            _ => null
        };
        if (string.IsNullOrEmpty(text) || text.Length > 64) return false;
        long whole = 0, fraction = 0;
        var integerDigits = 0;
        var fractionalDigits = 0;
        var afterPoint = false;
        foreach (var c in text)
        {
            if (c == '.' && !afterPoint && integerDigits > 0) { afterPoint = true; continue; }
            if (c < '0' || c > '9') return false;
            var digit = c - '0';
            if (!afterPoint)
            {
                integerDigits++;
                whole = whole * 10 + digit;
                if (whole > 500_000) return false;
            }
            else
            {
                fractionalDigits++;
                if (fractionalDigits <= 2) fraction = fraction * 10 + digit;
                else if (digit != 0) return false;
            }
        }
        if (integerDigits == 0 || (afterPoint && fractionalDigits == 0)) return false;
        if (fractionalDigits == 1) fraction *= 10;
        var result = whole * 100 + fraction;
        if (result > 50_000_000) return false;
        value = result;
        return true;
    }
    private static bool LowRisk(JsonElement root)
    {
        if (!root.TryGetProperty("risk_level", out var element)) return false;
        if (element.ValueKind == JsonValueKind.String) return element.GetString() == "0";
        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var value) && value == 0;
    }
    private static bool Text(JsonElement root, string name, out string value)
    {
        value = "";
        if (!root.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String) return false;
        value = element.GetString() ?? "";
        return value.Length > 0;
    }

    public void Dispose() => client.Dispose();
}
