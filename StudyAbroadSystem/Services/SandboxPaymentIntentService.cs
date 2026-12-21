using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.Services;

// Unwired source only. An intent does not create a gateway session or mark a payment paid.
public static class SandboxPaymentIntentService
{
    // Future callers must obtain ownerId from an authenticated Student principal. snapshotKey
    // is only a lookup key, not authorization or a client-supplied amount.
    public static async Task<SandboxPaymentIntent?> PrepareAsync(ApplicationDbContext db, string? ownerId,
        string? snapshotKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 450 || snapshotKey is null ||
            snapshotKey.Length != 32 || !snapshotKey.All(Uri.IsHexDigit)) return null;
        var transactionId = "S" + Guid.NewGuid().ToString("N")[..27];
        var now = DateTimeOffset.UtcNow;
        var nowSeconds = now.ToUnixTimeSeconds();
        // One immutable intent per booking, regardless of repeated requests or different snapshots.
        // Insert checks current state in the database; a conflicting booking is left unchanged.
        await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [SandboxPaymentIntents]
            ([BookingRequestId], [SandboxPriceSnapshotId], [TransactionId], [CreatedAtUtc])
            SELECT b.[Id], s.[Id], {transactionId}, {now}
            FROM [SandboxPriceSnapshots] AS s
            INNER JOIN [BookingRequests] AS b ON b.[Id] = s.[BookingRequestId]
            INNER JOIN [TutorRateDecisions] AS r ON r.[Id] = s.[TutorRateDecisionId] AND r.[TutorUserId] = b.[TutorUserId]
            INNER JOIN [AspNetUsers] AS u ON u.[Id] = b.[TutorUserId]
            WHERE s.[SnapshotKey] = {snapshotKey} AND s.[StudentUserId] = {ownerId} AND b.[StudentUserId] = {ownerId}
              AND b.[Status] = {(int)BookingStatus.Accepted} AND b.[StartUnixSeconds] > {nowSeconds}
              AND b.[StartUnixSeconds] = s.[StartUnixSeconds] AND b.[DurationMinutes] = s.[DurationMinutes] AND b.[ConversationVersion] = s.[BookingVersion]
              AND r.[Id] = (SELECT MAX(latest.[Id]) FROM [TutorRateDecisions] AS latest WHERE latest.[TutorUserId] = b.[TutorUserId])
              AND r.[HourlyRateBdt] BETWEEN 1 AND 1000000 AND r.[HourlyRateBdt] = s.[HourlyRateBdt]
              AND s.[AmountPaisa] = ((r.[HourlyRateBdt] * 100 * b.[DurationMinutes] + 30) / 60) AND s.[AmountPaisa] BETWEEN 1000 AND 50000000
              AND u.[EmailConfirmed] = 1 AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS role ON role.[Id] = ur.[RoleId]
                      WHERE ur.[UserId] = b.[TutorUserId] AND role.[Name] = {AppRoles.Tutor})
              AND EXISTS (SELECT 1 FROM [AspNetUsers] AS student INNER JOIN [AspNetUserRoles] AS sur ON sur.[UserId] = student.[Id]
                          INNER JOIN [AspNetRoles] AS sr ON sr.[Id] = sur.[RoleId]
                          WHERE student.[Id] = {ownerId} AND student.[EmailConfirmed] = 1 AND sr.[Name] = {AppRoles.Student})
            ON CONFLICT([BookingRequestId]) DO NOTHING", cancellationToken);
        // Recheck all snapshot and booking predicates on replay; a failed INSERT must not
        // return an intent whose booking, rate, confirmation or tutor role has since changed.
        // This is only a point-in-time read, not authority to dispatch or settle a payment.
        var lookupSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return await db.SandboxPaymentIntents.FromSqlInterpolated($@"SELECT i.* FROM [SandboxPaymentIntents] AS i
            INNER JOIN [SandboxPriceSnapshots] AS s ON s.[Id] = i.[SandboxPriceSnapshotId] AND s.[BookingRequestId] = i.[BookingRequestId]
            INNER JOIN [BookingRequests] AS b ON b.[Id] = i.[BookingRequestId]
            INNER JOIN [TutorRateDecisions] AS r ON r.[Id] = s.[TutorRateDecisionId] AND r.[TutorUserId] = b.[TutorUserId]
            INNER JOIN [AspNetUsers] AS u ON u.[Id] = b.[TutorUserId]
            WHERE s.[SnapshotKey] = {snapshotKey} AND s.[StudentUserId] = {ownerId} AND b.[StudentUserId] = {ownerId}
              AND b.[Status] = {(int)BookingStatus.Accepted} AND b.[StartUnixSeconds] > {lookupSeconds}
              AND b.[StartUnixSeconds] = s.[StartUnixSeconds] AND b.[DurationMinutes] = s.[DurationMinutes] AND b.[ConversationVersion] = s.[BookingVersion]
              AND r.[Id] = (SELECT MAX(latest.[Id]) FROM [TutorRateDecisions] AS latest WHERE latest.[TutorUserId] = b.[TutorUserId])
              AND r.[HourlyRateBdt] BETWEEN 1 AND 1000000 AND r.[HourlyRateBdt] = s.[HourlyRateBdt]
              AND s.[AmountPaisa] = ((r.[HourlyRateBdt] * 100 * b.[DurationMinutes] + 30) / 60) AND s.[AmountPaisa] BETWEEN 1000 AND 50000000
              AND u.[EmailConfirmed] = 1 AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS role ON role.[Id] = ur.[RoleId]
                      WHERE ur.[UserId] = b.[TutorUserId] AND role.[Name] = {AppRoles.Tutor})
              AND EXISTS (SELECT 1 FROM [AspNetUsers] AS student INNER JOIN [AspNetUserRoles] AS sur ON sur.[UserId] = student.[Id]
                          INNER JOIN [AspNetRoles] AS sr ON sr.[Id] = sur.[RoleId]
                          WHERE student.[Id] = {ownerId} AND student.[EmailConfirmed] = 1 AND sr.[Name] = {AppRoles.Student})")
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
    }
}
