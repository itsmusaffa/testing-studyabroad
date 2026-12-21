using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.Services;

// Unwired source foundation. A snapshot is not a reservation, payment or authorization to charge.
public static class SandboxPriceSnapshotService
{
    // ownerId must come from an authenticated Student principal in any future caller.
    // The displayed expected values are only conflict guards; they never set the amount.
    public static async Task<string?> CaptureAsync(ApplicationDbContext db, string? ownerId, int bookingId,
        long expectedRateDecisionId, long expectedStartUnixSeconds, int expectedDurationMinutes, int expectedBookingVersion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 450 || bookingId < 1 || expectedRateDecisionId < 1 ||
            expectedStartUnixSeconds < 1 || expectedDurationMinutes is < 1 or > 1440 || expectedBookingVersion < 1) return null;
        var key = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;
        var nowSeconds = now.ToUnixTimeSeconds();
        // The INSERT itself reads the current booking and latest approved rate. Arithmetic
        // is integer paisa, half-up, and all money/rate values come from the database.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [SandboxPriceSnapshots]
            ([SnapshotKey], [BookingRequestId], [BookingVersion], [StudentUserId], [TutorRateDecisionId], [StartUnixSeconds], [DurationMinutes], [HourlyRateBdt], [AmountPaisa], [CreatedAtUtc])
            SELECT {key}, b.[Id], b.[ConversationVersion], b.[StudentUserId], r.[Id], b.[StartUnixSeconds], b.[DurationMinutes], r.[HourlyRateBdt],
                   ((r.[HourlyRateBdt] * 100 * b.[DurationMinutes] + 30) / 60), {now}
            FROM [BookingRequests] AS b
            INNER JOIN [TutorRateDecisions] AS r ON r.[TutorUserId] = b.[TutorUserId]
            INNER JOIN [AspNetUsers] AS u ON u.[Id] = b.[TutorUserId]
            WHERE b.[Id] = {bookingId} AND b.[StudentUserId] = {ownerId} AND b.[Status] = {(int)BookingStatus.Accepted}
              AND b.[StartUnixSeconds] > {nowSeconds} AND b.[StartUnixSeconds] = {expectedStartUnixSeconds} AND b.[DurationMinutes] = {expectedDurationMinutes}
              AND b.[ConversationVersion] = {expectedBookingVersion}
              AND r.[Id] = {expectedRateDecisionId} AND r.[Id] = (SELECT MAX(latest.[Id]) FROM [TutorRateDecisions] AS latest WHERE latest.[TutorUserId] = b.[TutorUserId])
              AND r.[HourlyRateBdt] BETWEEN 1 AND 1000000 AND u.[EmailConfirmed] = 1
              AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS role ON role.[Id] = ur.[RoleId]
                          WHERE ur.[UserId] = b.[TutorUserId] AND role.[Name] = {AppRoles.Tutor})
              AND EXISTS (SELECT 1 FROM [AspNetUsers] AS student INNER JOIN [AspNetUserRoles] AS sur ON sur.[UserId] = student.[Id]
                          INNER JOIN [AspNetRoles] AS sr ON sr.[Id] = sur.[RoleId]
                          WHERE student.[Id] = {ownerId} AND student.[EmailConfirmed] = 1 AND sr.[Name] = {AppRoles.Student})
              AND ((r.[HourlyRateBdt] * 100 * b.[DurationMinutes] + 30) / 60) BETWEEN 1000 AND 50000000", cancellationToken);
        return inserted == 1 ? key : null;
    }
}
