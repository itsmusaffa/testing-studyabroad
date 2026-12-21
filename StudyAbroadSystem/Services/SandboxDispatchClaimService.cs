using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.Services;

// Unwired foundation only: this never sends a request, returns a gateway URL,
// marks a payment, grants an entitlement, or authorizes an automatic retry.
public static class SandboxDispatchClaimService
{
    // Future callers must authenticate the Student, pass their server-side user ID,
    // and use a separately reviewed and persisted reconciliation workflow.
    // A true result means the conditional update committed. A crash, cancellation,
    // commit error or timeout is UNKNOWN, including before any provider request.
    public static async Task<bool> TryClaimAsync(ApplicationDbContext db, string? ownerId, long intentId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 450 || intentId < 1) return false;
        // Do not participate in caller transactions: a later rollback must not undo
        // a claim after a caller has begun provider dispatch. Own and commit a SQLite
        // transaction first, also causing a connection-level BEGIN to fail closed.
        // This contract and SQLite durability still require runtime verification.
        if (db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw new InvalidOperationException("A sandbox dispatch claim cannot use a caller transaction.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var nowSeconds = now.ToUnixTimeSeconds();
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [SandboxPaymentIntents]
            SET [DispatchClaimedAtUtc] = {now}
            WHERE [Id] = {intentId} AND [DispatchClaimedAtUtc] IS NULL
              AND EXISTS (
                SELECT 1 FROM [SandboxPriceSnapshots] AS s
                INNER JOIN [BookingRequests] AS b ON b.[Id] = s.[BookingRequestId]
                INNER JOIN [TutorRateDecisions] AS r ON r.[Id] = s.[TutorRateDecisionId] AND r.[TutorUserId] = b.[TutorUserId]
                INNER JOIN [AspNetUsers] AS tutor ON tutor.[Id] = b.[TutorUserId]
                WHERE s.[Id] = [SandboxPaymentIntents].[SandboxPriceSnapshotId]
                  AND b.[Id] = [SandboxPaymentIntents].[BookingRequestId]
                  AND s.[StudentUserId] = {ownerId} AND b.[StudentUserId] = {ownerId}
                  AND b.[Status] = {(int)BookingStatus.Accepted} AND b.[StartUnixSeconds] > {nowSeconds}
                  AND b.[StartUnixSeconds] = s.[StartUnixSeconds] AND b.[DurationMinutes] = s.[DurationMinutes]
                  AND b.[ConversationVersion] = s.[BookingVersion]
                  AND r.[Id] = (SELECT MAX(latest.[Id]) FROM [TutorRateDecisions] AS latest WHERE latest.[TutorUserId] = b.[TutorUserId])
                  AND r.[HourlyRateBdt] BETWEEN 1 AND 1000000 AND r.[HourlyRateBdt] = s.[HourlyRateBdt]
                  AND s.[AmountPaisa] = ((r.[HourlyRateBdt] * 100 * b.[DurationMinutes] + 30) / 60)
                  AND s.[AmountPaisa] BETWEEN 1000 AND 50000000
                  AND tutor.[EmailConfirmed] = 1 AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur
                      INNER JOIN [AspNetRoles] AS role ON role.[Id] = ur.[RoleId]
                      WHERE ur.[UserId] = b.[TutorUserId] AND role.[Name] = {AppRoles.Tutor})
                  AND EXISTS (SELECT 1 FROM [AspNetUsers] AS student INNER JOIN [AspNetUserRoles] AS sur ON sur.[UserId] = student.[Id]
                      INNER JOIN [AspNetRoles] AS sr ON sr.[Id] = sur.[RoleId]
                      WHERE student.[Id] = {ownerId} AND student.[EmailConfirmed] = 1 AND sr.[Name] = {AppRoles.Student})
              )", cancellationToken);
        if (changed != 1) return false;
        // A commit failure or cancellation must propagate as unknown, never as a
        // permission to contact the provider or automatically retry the claim.
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
