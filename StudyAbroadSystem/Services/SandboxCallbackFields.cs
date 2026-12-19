using Microsoft.AspNetCore.Http;

namespace StudyAbroadSystem.Services;

// Unwired parser for later sandbox callback investigation. It does not validate a
// payment, contact the provider, change state, or authenticate the sender.
public sealed record SandboxCallbackFields(string TransactionId, string ValidationId)
{
    public static bool TryRead(IFormCollection? form, out SandboxCallbackFields? fields)
    {
        fields = null;
        if (form is null || form.Files.Count != 0 || form.Count > 32) return false;
        string? transactionId = null, validationId = null;
        var characters = 0;
        foreach (var (key, values) in form)
        {
            if (string.IsNullOrEmpty(key) || key.Length > 100 || values.Count != 1) return false;
            var value = values[0];
            if (value is null || value.Length > 2048) return false;
            characters += key.Length + value.Length;
            if (characters > 8192) return false;
            if (string.Equals(key, "tran_id", StringComparison.OrdinalIgnoreCase))
            {
                if (transactionId is not null) return false;
                transactionId = value;
            }
            else if (string.Equals(key, "val_id", StringComparison.OrdinalIgnoreCase))
            {
                if (validationId is not null) return false;
                validationId = value;
            }
        }
        if (!SafeId(transactionId, 30) || !SafeId(validationId, 50)) return false;
        fields = new SandboxCallbackFields(transactionId!, validationId!);
        return true;
    }
    private static bool SafeId(string? value, int max) => !string.IsNullOrEmpty(value) && value.Length <= max &&
        value.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_');
}
