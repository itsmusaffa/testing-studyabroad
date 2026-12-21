using Microsoft.AspNetCore.Http;
using StudyAbroadSystem.Data;

namespace StudyAbroadSystem.Services;

// Experimental and unwired: this is not an HTTP endpoint, sender authentication,
// callback inbox, payment state, settlement or entitlement mechanism.
public static class SandboxCallbackProcessor
{
    // Caller must enforce request body/form limits before parsing, validate HTTP
    // method and content type, apply rate limits, and obtain sandbox credentials
    // only from trusted server configuration. Do not log callback fields, secrets,
    // provider requests or responses. No controller currently calls this method.
    // A returned result is not an instruction to acknowledge a real provider event:
    // durable retention, retry/reconciliation and status mappings remain unverified.
    public static async Task<SandboxEvidenceResult> ProcessAsync(ApplicationDbContext db, SandboxOrderValidator validator,
        IFormCollection? form, string? storeId, string? storePassword, CancellationToken cancellationToken = default)
    {
        if (!SandboxCallbackFields.TryRead(form, out var fields) || fields is null)
            return SandboxEvidenceResult.Rejected;
        // The parser extracts identifiers only. Callback status, amount, currency and
        // risk are untrusted and never become proof or determine a successful result.
        return await SandboxEvidenceRecorder.RecordAsync(db, validator, storeId, storePassword,
            fields.TransactionId, fields.ValidationId, cancellationToken);
    }
}
