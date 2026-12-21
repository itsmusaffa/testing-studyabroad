using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.Services;

public enum SandboxDispatchOutcome { RejectedBeforeClaim, Unknown, ReadyForSandboxRedirect }

// A gateway URL may contain a session token. Never log this object or URL.
// A ready result is not a payment, reservation or entitlement.
public sealed class SandboxDispatchResult
{
    public SandboxDispatchOutcome Outcome { get; }
    public Uri? GatewayUrl { get; }
    internal SandboxDispatchResult(SandboxDispatchOutcome outcome, Uri? gatewayUrl = null)
    {
        Outcome = outcome;
        GatewayUrl = gatewayUrl;
    }
    public override string ToString() => Outcome.ToString();
}

// Experimental, UNWIRED composition. No controller calls this service. The provider
// contract, logging, callbacks, booking races, durable recovery and access controls
// are not verified. Do not connect it to users or real data.
public static class SandboxSessionDispatchService
{
    // The owner must be obtained from an authenticated Student principal; secrets and
    // callback origin must be trusted server-only configuration, never browser input.
    // Unknown includes an existing claim, a network timeout, cancellation or database
    // uncertainty. Treat any thrown exception as unknown too: a claim may have
    // committed. Never automatically retry or manually mark success.
    public static async Task<SandboxDispatchResult> DispatchAsync(ApplicationDbContext db, SandboxSessionClient client,
        string? ownerId, string? snapshotKey, string? storeId, string? storePassword, Uri? callbackOrigin,
        CancellationToken cancellationToken = default)
    {
        if (!SandboxSessionClient.HasValidConfiguration(storeId, storePassword, callbackOrigin) ||
            string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 450 || snapshotKey is null ||
            snapshotKey.Length != 32 || !snapshotKey.All(Uri.IsHexDigit))
            return new(SandboxDispatchOutcome.RejectedBeforeClaim);
        if (db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            return new(SandboxDispatchOutcome.RejectedBeforeClaim);
        try
        {
            var intent = await SandboxPaymentIntentService.PrepareAsync(db, ownerId, snapshotKey, cancellationToken);
            if (intent is null) return new(SandboxDispatchOutcome.RejectedBeforeClaim);
            var snapshot = await db.SandboxPriceSnapshots.AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == intent.SandboxPriceSnapshotId && s.BookingRequestId == intent.BookingRequestId &&
                    s.SnapshotKey == snapshotKey && s.StudentUserId == ownerId, cancellationToken);
            if (snapshot is null) return new(SandboxDispatchOutcome.RejectedBeforeClaim);
            if (!await SandboxDispatchClaimService.TryClaimAsync(db, ownerId, intent.Id, cancellationToken))
                return new(SandboxDispatchOutcome.Unknown);

            // This point-in-time recheck narrows, but cannot close, the race between
            // eligibility and external dispatch. An attempted claim is never reset.
            var current = await SandboxPaymentIntentService.PrepareAsync(db, ownerId, snapshotKey, cancellationToken);
            var currentSnapshot = await db.SandboxPriceSnapshots.AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == snapshot.Id, cancellationToken);
            if (current is null || current.Id != intent.Id || current.TransactionId != intent.TransactionId ||
                current.BookingRequestId != intent.BookingRequestId || current.SandboxPriceSnapshotId != intent.SandboxPriceSnapshotId ||
                current.DispatchClaimedAtUtc is null || currentSnapshot is null || !SameSnapshot(snapshot, currentSnapshot))
                return new(SandboxDispatchOutcome.Unknown);
            if (cancellationToken.IsCancellationRequested) return new(SandboxDispatchOutcome.Unknown);
            var response = await client.CreateAsync(storeId, storePassword, callbackOrigin, snapshot, intent.TransactionId, cancellationToken);
            return response.Outcome == SandboxSessionOutcome.ReadyForSandboxRedirect && response.GatewayUrl is not null
                ? new(SandboxDispatchOutcome.ReadyForSandboxRedirect, response.GatewayUrl)
                : new(SandboxDispatchOutcome.Unknown);
        }
        catch (OperationCanceledException) { return new(SandboxDispatchOutcome.Unknown); }
        catch (DbException) { return new(SandboxDispatchOutcome.Unknown); }
    }

    private static bool SameSnapshot(SandboxPriceSnapshot a, SandboxPriceSnapshot b) =>
        a.Id == b.Id && a.SnapshotKey == b.SnapshotKey && a.BookingRequestId == b.BookingRequestId &&
        a.BookingVersion == b.BookingVersion && a.StudentUserId == b.StudentUserId && a.TutorRateDecisionId == b.TutorRateDecisionId &&
        a.StartUnixSeconds == b.StartUnixSeconds && a.DurationMinutes == b.DurationMinutes && a.HourlyRateBdt == b.HourlyRateBdt &&
        a.AmountPaisa == b.AmountPaisa;
}
