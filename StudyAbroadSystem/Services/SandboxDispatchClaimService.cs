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
    // A true result only means the conditional update succeeded. A crash or timeout
    // after a claim is UNKNOWN, including a crash before any provider request.
    public static async Task<bool> TryClaimAsync(ApplicationDbContext db, string? ownerId, long intentId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 450 || intentId < 1) return false;
        // The claim must not be rolled back after a caller has contacted a provider.
        // Even without an EF/ambient transaction, dispatch integration and SQLite
        // durability must be reviewed before relying on this foundation.
        if (db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw new InvalidOperationException("A sandbox dispatch claim cannot use a caller transaction.");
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
        return changed == 1;
    }
}
