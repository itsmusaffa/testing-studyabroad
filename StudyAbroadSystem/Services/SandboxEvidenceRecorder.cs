using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;

namespace StudyAbroadSystem.Services;

// Unwired source only. No result from this service marks a booking paid or grants an entitlement.
public enum SandboxEvidenceResult { RecordedForReview, Duplicate, Conflict, Rejected, NeedsReview, Unavailable }

public static class SandboxEvidenceRecorder
{
    // Credentials must come from server-only sandbox configuration, not callback fields.
    // Future public callbacks require rate limits, bounded bodies and additional reconciliation.
    public static async Task<SandboxEvidenceResult> RecordAsync(ApplicationDbContext db, SandboxOrderValidator validator,
        string? storeId, string? storePassword, string? transactionId, string? validationId,
        CancellationToken cancellationToken = default)
    {
        if (!SafeId(transactionId, 30) || !SafeId(validationId, 50)) return SandboxEvidenceResult.Rejected;
        var intent = await db.SandboxPaymentIntents.AsNoTracking().Where(x => x.TransactionId == transactionId && x.BookingRequestId == x.Snapshot.BookingRequestId)
            .Select(x => new { x.Id, BookingId = x.BookingRequestId, SnapshotId = x.SandboxPriceSnapshotId,
                x.Snapshot.SnapshotKey, x.Snapshot.StudentUserId, x.Snapshot.TutorRateDecisionId, x.Snapshot.StartUnixSeconds, x.Snapshot.DurationMinutes,
                x.Snapshot.HourlyRateBdt, x.Snapshot.AmountPaisa, x.Snapshot.BookingVersion }).SingleOrDefaultAsync(cancellationToken);
        if (intent is null) return SandboxEvidenceResult.Rejected;

        // Never trust status, amount or currency from the callback; the validator calls the
        // fixed sandbox provider endpoint and checks them against the persisted server snapshot.
        var validation = await validator.ValidateAsync(storeId, storePassword, validationId, transactionId, intent.AmountPaisa, cancellationToken);
        if (validation == SandboxValidationResult.Unavailable) return SandboxEvidenceResult.Unavailable;
        if (validation == SandboxValidationResult.Review) return SandboxEvidenceResult.NeedsReview;
        if (validation != SandboxValidationResult.Matches) return SandboxEvidenceResult.Rejected;

        var now = DateTimeOffset.UtcNow;
        // Both the intent and provider validation ID are unique. Duplicate callbacks cannot
        // create another evidence record; conflicts with different IDs require reconciliation.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [SandboxValidationEvidence]
            ([SandboxPaymentIntentId], [ValidationId], [RecordedAtUtc])
            SELECT i.[Id], {validationId}, {now} FROM [SandboxPaymentIntents] AS i
            INNER JOIN [SandboxPriceSnapshots] AS s ON s.[Id] = i.[SandboxPriceSnapshotId] AND s.[BookingRequestId] = i.[BookingRequestId]
            WHERE i.[Id] = {intent.Id} AND i.[TransactionId] = {transactionId} AND i.[BookingRequestId] = {intent.BookingId}
              AND s.[Id] = {intent.SnapshotId} AND s.[AmountPaisa] = {intent.AmountPaisa} AND s.[BookingVersion] = {intent.BookingVersion}
              AND s.[SnapshotKey] = {intent.SnapshotKey} AND s.[StudentUserId] = {intent.StudentUserId} AND s.[TutorRateDecisionId] = {intent.TutorRateDecisionId}
              AND s.[StartUnixSeconds] = {intent.StartUnixSeconds} AND s.[DurationMinutes] = {intent.DurationMinutes}
              AND s.[HourlyRateBdt] = {intent.HourlyRateBdt}
            ON CONFLICT DO NOTHING", cancellationToken);
        if (inserted == 1) return SandboxEvidenceResult.RecordedForReview;
        // Validation occurred over a network call. Do not call a replay a duplicate if
        // the local snapshot binding changed in the meantime. This is not settlement.
        var unchanged = await db.SandboxPaymentIntents.AsNoTracking().AnyAsync(x => x.Id == intent.Id && x.TransactionId == transactionId &&
            x.BookingRequestId == intent.BookingId && x.SandboxPriceSnapshotId == intent.SnapshotId &&
            x.Snapshot.BookingRequestId == intent.BookingId && x.Snapshot.AmountPaisa == intent.AmountPaisa && x.Snapshot.BookingVersion == intent.BookingVersion &&
            x.Snapshot.SnapshotKey == intent.SnapshotKey && x.Snapshot.StudentUserId == intent.StudentUserId && x.Snapshot.TutorRateDecisionId == intent.TutorRateDecisionId &&
            x.Snapshot.StartUnixSeconds == intent.StartUnixSeconds && x.Snapshot.DurationMinutes == intent.DurationMinutes &&
            x.Snapshot.HourlyRateBdt == intent.HourlyRateBdt, cancellationToken);
        if (!unchanged) return SandboxEvidenceResult.Rejected;
        var same = await db.SandboxValidationEvidence.AsNoTracking().AnyAsync(x => x.SandboxPaymentIntentId == intent.Id && x.ValidationId == validationId, cancellationToken);
        return same ? SandboxEvidenceResult.Duplicate : SandboxEvidenceResult.Conflict;
    }

    private static bool SafeId(string? value, int max) => !string.IsNullOrEmpty(value) && value.Length <= max &&
        value.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_');
}
