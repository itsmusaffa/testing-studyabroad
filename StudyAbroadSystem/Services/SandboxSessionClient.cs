using System.Globalization;
using System.Net;
using System.Text.Json;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.Services;

public enum SandboxSessionOutcome { ReadyForSandboxRedirect, RejectedInput, Unknown }

// Does not expose a payment endpoint, set payment state or perform automatic retries.
public sealed class SandboxSessionResult
{
    public SandboxSessionOutcome Outcome { get; }
    public Uri? GatewayUrl { get; }
    internal SandboxSessionResult(SandboxSessionOutcome outcome, Uri? gatewayUrl = null) { Outcome = outcome; GatewayUrl = gatewayUrl; }
    // A gateway URL may contain a session token: never include it in logs.
    public override string ToString() => Outcome.ToString();
}

public sealed class SandboxSessionClient : IDisposable
{
    private const string Endpoint = "https://sandbox.sslcommerz.com/gwprocess/v4/api.php";
    private const int MaxResponseBytes = 65536;
    private readonly HttpClient client;

    // Handler injection is for isolated tests only, never from a request or public configuration.
    public SandboxSessionClient(HttpMessageHandler? handler = null)
    {
        client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false })
        { Timeout = TimeSpan.FromSeconds(10) };
    }

    // Future callers must load snapshot/transactionId from their own authorized server-side store,
    // atomically recheck eligibility, and use a persisted idempotent attempt before invoking this.
    // Callback origin is trusted server configuration, never Host headers or browser input.
    public async Task<SandboxSessionResult> CreateAsync(string? storeId, string? storePassword, Uri? callbackOrigin,
        SandboxPriceSnapshot? snapshot, string? transactionId, CancellationToken cancellationToken = default)
    {
        if (!HasValidConfiguration(storeId, storePassword, callbackOrigin) ||
            !SafeId(transactionId, 30) || snapshot is null || snapshot.AmountPaisa is < 1000 or > 50_000_000)
            return new(SandboxSessionOutcome.RejectedInput);
        var baseUri = callbackOrigin!;
        var values = new Dictionary<string, string>
        {
            ["store_id"] = storeId!, ["store_passwd"] = storePassword!,
            ["total_amount"] = (snapshot.AmountPaisa / 100m).ToString("F2", CultureInfo.InvariantCulture),
            ["currency"] = "BDT", ["tran_id"] = transactionId!,
            ["success_url"] = new Uri(baseUri, "/SandboxPayments/Success").AbsoluteUri,
            ["fail_url"] = new Uri(baseUri, "/SandboxPayments/Fail").AbsoluteUri,
            ["cancel_url"] = new Uri(baseUri, "/SandboxPayments/Cancel").AbsoluteUri,
            ["ipn_url"] = new Uri(baseUri, "/SandboxPayments/Ipn").AbsoluteUri,
            // Deliberately fictional test-only information; never send real student data.
            ["cus_name"] = "Fictional Sandbox User", ["cus_email"] = "sandbox@example.invalid",
            ["cus_add1"] = "Fictional Address", ["cus_city"] = "Fictional City", ["cus_postcode"] = "0000",
            ["cus_country"] = "Bangladesh", ["cus_phone"] = "00000000000",
            ["shipping_method"] = "NO", ["product_name"] = "Fictional tutoring session",
            ["product_category"] = "Fictional education", ["product_profile"] = "non-physical-goods"
        };
        // A timeout or malformed/non-success response is UNKNOWN, not proof that no session exists.
        // Do not retry automatically. Never log the request, response, credentials or gateway URL.
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = new FormUrlEncodedContent(values) };
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength > MaxResponseBytes) return new(SandboxSessionOutcome.Unknown);
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            var bytes = new byte[MaxResponseBytes + 1];
            var total = 0;
            while (total < bytes.Length)
            {
                var read = await stream.ReadAsync(bytes.AsMemory(total, bytes.Length - total), deadline.Token);
                if (read == 0) break;
                total += read;
            }
            if (total > MaxResponseBytes) return new(SandboxSessionOutcome.Unknown);
            return ParseResponse(bytes.AsMemory(0, total));
        }
        catch (HttpRequestException) { return new(SandboxSessionOutcome.Unknown); }
        catch (IOException) { return new(SandboxSessionOutcome.Unknown); }
        catch (OperationCanceledException) { return new(SandboxSessionOutcome.Unknown); }
    }

    private static SandboxSessionResult ParseResponse(ReadOnlyMemory<byte> json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return new(SandboxSessionOutcome.Unknown);
            // Reject case-variant duplicate fields as ambiguous too. Required names remain
            // case-sensitive below until the provider contract is independently verified.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in root.EnumerateObject()) if (!names.Add(property.Name)) return new(SandboxSessionOutcome.Unknown);
            if (!Text(root, "status", out var status) || status != "SUCCESS" ||
                !Text(root, "sessionkey", out var sessionKey) || !SafeId(sessionKey, 128) ||
                !Text(root, "GatewayPageURL", out var url) || url.Length > 2048 || url.Any(char.IsControl) || url.Contains('\\') ||
                !Uri.TryCreate(url, UriKind.Absolute, out var gateway) ||
                gateway.Scheme != Uri.UriSchemeHttps || gateway.IdnHost != "sandbox.sslcommerz.com" || !gateway.IsDefaultPort ||
                !string.IsNullOrEmpty(gateway.UserInfo) || !string.IsNullOrEmpty(gateway.Fragment) || !SafeGatewayPath(gateway))
                return new(SandboxSessionOutcome.Unknown);
            return new(SandboxSessionOutcome.ReadyForSandboxRedirect, gateway);
        }
        catch (JsonException) { return new(SandboxSessionOutcome.Unknown); }
    }

    // Configuration checks do not prove that credentials, callback reachability,
    // provider contract or logging/diagnostics are safe.
    public static bool HasValidConfiguration(string? storeId, string? storePassword, Uri? callbackOrigin) =>
        !string.IsNullOrWhiteSpace(storeId) && storeId.Length <= 30 &&
        !string.IsNullOrWhiteSpace(storePassword) && storePassword.Length <= 30 && SafeOrigin(callbackOrigin);

    // Conservative provisional path constraint: actual provider URLs and any
    // subsequent redirects require independent verification before integration.
    private static bool SafeGatewayPath(Uri uri)
    {
        const string prefix = "/EasyCheckOut/";
        var path = uri.AbsolutePath;
        return path.StartsWith(prefix, StringComparison.Ordinal) && path.Length > prefix.Length && !path.Contains('%');
    }
    private static bool SafeOrigin(Uri? uri) => uri is not null && uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps &&
        uri.HostNameType == UriHostNameType.Dns && uri.IsDefaultPort && uri.AbsolutePath == "/" &&
        uri.IdnHost != "localhost" && !uri.IdnHost.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) &&
        string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.UserInfo) &&
        uri.AbsoluteUri.Length <= 200;
    private static bool SafeId(string? value, int max) => !string.IsNullOrEmpty(value) && value.Length <= max &&
        value.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_');
    private static bool Text(JsonElement root, string name, out string value)
    {
        value = "";
        if (!root.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String) return false;
        value = element.GetString() ?? "";
        return value.Length > 0;
    }
    public void Dispose() => client.Dispose();
}
