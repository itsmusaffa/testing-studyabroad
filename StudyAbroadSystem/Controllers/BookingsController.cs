using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BookingsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private static bool TryFutureUtc(string? text, out long seconds)
    {
        seconds = 0;
        if (!DateTime.TryParseExact(text, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return false;
        seconds = new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)).ToUnixTimeSeconds();
        return seconds > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
    [HttpGet, ActionName("Request"), Authorize(Roles = AppRoles.Student)] public IActionResult RequestSession(string? tutorUserId)
    {
        if (string.IsNullOrWhiteSpace(tutorUserId) || tutorUserId.Length > 450) return BadRequest();
        return View("Request", new BookingInput { TutorUserId = tutorUserId });
    }
    [HttpPost, ActionName("Request"), Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> RequestSession(BookingInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (input.TutorUserId == userId) ModelState.AddModelError("", "You cannot request a session with yourself.");
        if (input.DurationMinutes is < 1 or > 1440) ModelState.AddModelError(nameof(input.DurationMinutes), "Duration must be between 1 and 1,440 minutes.");
        if (!TryFutureUtc(input.StartUtc, out var start)) ModelState.AddModelError(nameof(input.StartUtc), "Enter a future UTC date and time.");
        if (!ModelState.IsValid) return View("Request", input);
        // Eligibility must hold at insertion time, including after role removal.
        var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [BookingRequests]
            ([StudentUserId], [TutorUserId], [StartUnixSeconds], [DurationMinutes], [Status], [CreatedAtUtc], [UpdatedAtUtc])
            SELECT {userId}, t.[UserId], {start}, {input.DurationMinutes}, {(int)BookingStatus.Pending}, {now}, {now}
            FROM [TutorProfiles] AS t INNER JOIN [AspNetUsers] AS u ON u.[Id] = t.[UserId]
            WHERE t.[UserId] = {input.TutorUserId} AND t.[IsDiscoverable] = 1 AND u.[EmailConfirmed] = 1
            AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                        WHERE ur.[UserId] = t.[UserId] AND r.[Name] = {AppRoles.Tutor})
            AND EXISTS (SELECT 1 FROM [AspNetUsers] AS student
                        INNER JOIN [AspNetUserRoles] AS sur ON sur.[UserId] = student.[Id]
                        INNER JOIN [AspNetRoles] AS sr ON sr.[Id] = sur.[RoleId]
                        WHERE student.[Id] = {userId} AND student.[EmailConfirmed] = 1 AND sr.[Name] = {AppRoles.Student})");
        if (inserted != 1) return NotFound();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = input.TutorUserId, Target = NotificationTarget.TutorBookings, Message = "A student requested a session." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "Your request is pending tutor review. No payment was taken."; return RedirectToAction(nameof(MyRequests));
    }
    [HttpGet, Authorize(Roles = AppRoles.Student)] public async Task<IActionResult> MyRequests(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.BookingRequests.AsNoTracking().Where(x => x.StudentUserId == id);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var requests = await query.Include(x => x.Tutor).OrderByDescending(x => x.Id).Take(101).ToListAsync();
        return View(BookingPage(requests, beforeId));
    }
    private static BookingHistoryPage BookingPage(List<BookingRequest> requests, int? beforeId)
    {
        var hasMore = requests.Count > 100;
        if (hasMore) requests.RemoveAt(100);
        return new BookingHistoryPage { Requests = requests, BeforeId = beforeId, NextBeforeId = hasMore ? requests[^1].Id : null };
    }
    [HttpGet, Authorize(Roles = AppRoles.Student)] public async Task<IActionResult> SandboxQuote(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1) return BadRequest();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var booking = await db.BookingRequests.AsNoTracking().Where(x => x.Id == id && x.StudentUserId == userId && x.Status == BookingStatus.Accepted && x.StartUnixSeconds > now)
            .Select(x => new { x.Id, x.TutorUserId, x.StartUnixSeconds, x.DurationMinutes }).SingleOrDefaultAsync();
        if (booking is null) return NotFound();
        // Recheck current role and confirmation; an old approval is not sufficient by itself.
        var eligible = await db.TutorProfiles.AsNoTracking().AnyAsync(x => x.UserId == booking.TutorUserId && x.User.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == x.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor)));
        var rate = eligible ? await db.TutorRateDecisions.AsNoTracking().Where(x => x.TutorUserId == booking.TutorUserId)
            .OrderByDescending(x => x.Id).Select(x => x.HourlyRateBdt).FirstOrDefaultAsync() : null;
        return View(new SandboxQuotePage { BookingId = booking.Id, StartUnixSeconds = booking.StartUnixSeconds,
            DurationMinutes = booking.DurationMinutes, HourlyRateBdt = rate,
            TotalPaisa = rate.HasValue ? SandboxQuoteCalculator.TotalPaisa(rate.Value, booking.DurationMinutes) : null });
    }
    [HttpGet, Authorize(Roles = AppRoles.Tutor)] public async Task<IActionResult> Inbox(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.BookingRequests.AsNoTracking().Where(x => x.TutorUserId == id);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var requests = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        return View(BookingPage(requests, beforeId));
    }
    [HttpPost, Authorize(Roles = AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> Respond(int id, BookingStatus decision, long expectedStartUnixSeconds, int expectedDurationMinutes, int expectedConversationVersion)
    {
        var tutorId = CurrentUserId; if (tutorId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || expectedStartUnixSeconds < 1 || expectedDurationMinutes is < 1 or > 1440 || expectedConversationVersion < 1 || (decision != BookingStatus.Accepted && decision != BookingStatus.Declined)) return BadRequest();
        var now = DateTimeOffset.UtcNow; var nowSeconds = now.ToUnixTimeSeconds();
        // A tutor must respond to the time they actually saw, not a subsequent reschedule.
        var candidates = db.BookingRequests.Where(x => x.Id == id && x.TutorUserId == tutorId && x.Status == BookingStatus.Pending && x.StartUnixSeconds == expectedStartUnixSeconds && x.DurationMinutes == expectedDurationMinutes && x.ConversationVersion == expectedConversationVersion &&
            db.Users.Any(u => u.Id == tutorId && u.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor))));
        if (decision == BookingStatus.Accepted)
            candidates = candidates.Where(x => x.StartUnixSeconds > nowSeconds && !db.BookingRequests.Any(other => other.Id != x.Id && other.TutorUserId == tutorId && other.Status == BookingStatus.Accepted && other.StartUnixSeconds < x.StartUnixSeconds + x.DurationMinutes * 60L && x.StartUnixSeconds < other.StartUnixSeconds + other.DurationMinutes * 60L));
        // One atomic update checks owner, current state and overlapping accepted sessions.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await candidates.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, decision).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) { TempData["Notice"] = "The request was unavailable, no longer pending, in the past or conflicts with an accepted session."; return RedirectToAction(nameof(Inbox)); }
        var studentId = await db.BookingRequests.AsNoTracking().Where(x => x.Id == id && x.TutorUserId == tutorId).Select(x => x.StudentUserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = studentId, Target = NotificationTarget.StudentBookings, Message = decision == BookingStatus.Accepted ? "A tutor accepted your session request." : "A tutor declined your session request." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "The request status was updated. No payment was taken."; return RedirectToAction(nameof(Inbox));
    }
    [HttpPost, Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> Reschedule(RescheduleInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || input.Id < 1 || input.DurationMinutes is < 1 or > 1440 || input.ExpectedStartUnixSeconds < 1 || input.ExpectedDurationMinutes is < 1 or > 1440 || input.ExpectedConversationVersion < 1 || (input.ExpectedStatus != BookingStatus.Pending && input.ExpectedStatus != BookingStatus.Accepted) || !TryFutureUtc(input.StartUtc, out var start)) return BadRequest();
        var now = DateTimeOffset.UtcNow;
        // Accepted requests return to pending; the earlier accepted time is released.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.BookingRequests.Where(x => x.Id == input.Id && x.StudentUserId == id && x.Status == input.ExpectedStatus && x.StartUnixSeconds == input.ExpectedStartUnixSeconds && x.DurationMinutes == input.ExpectedDurationMinutes && x.ConversationVersion == input.ExpectedConversationVersion && x.ConversationVersion < int.MaxValue &&
            db.Users.Any(u => u.Id == id && u.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Student))))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.StartUnixSeconds, start).SetProperty(x => x.DurationMinutes, input.DurationMinutes).SetProperty(x => x.Status, BookingStatus.Pending).SetProperty(x => x.ConversationVersion, x => x.ConversationVersion + 1).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1)
        {
            if (!await db.BookingRequests.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.StudentUserId == id)) return NotFound();
            TempData["Notice"] = "This request changed. Review the current time and status before rescheduling.";
            return RedirectToAction(nameof(MyRequests));
        }
        var tutorId = await db.BookingRequests.AsNoTracking().Where(x => x.Id == input.Id && x.StudentUserId == id).Select(x => x.TutorUserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = tutorId, Target = NotificationTarget.TutorBookings, Message = "A student requested a new session time." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "The new time is pending tutor review; any earlier accepted time was released."; return RedirectToAction(nameof(MyRequests));
    }
    [HttpPost, Authorize(Roles = AppRoles.Student + "," + AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> Cancel(int id, BookingStatus expectedStatus, long expectedStartUnixSeconds, int expectedDurationMinutes, int expectedConversationVersion)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || (expectedStatus != BookingStatus.Pending && expectedStatus != BookingStatus.Accepted) || expectedStartUnixSeconds < 1 || expectedDurationMinutes is < 1 or > 1440 || expectedConversationVersion < 1) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var tutor = User.IsInRole(AppRoles.Tutor); var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.BookingRequests.Where(x => x.Id == id && x.Status == expectedStatus && x.StartUnixSeconds == expectedStartUnixSeconds && x.DurationMinutes == expectedDurationMinutes && x.ConversationVersion == expectedConversationVersion && ((student && x.StudentUserId == userId && db.Users.Any(u => u.Id == userId && u.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Student)))) ||
             (tutor && x.TutorUserId == userId && db.Users.Any(u => u.Id == userId && u.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor))))))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        var parties = await db.BookingRequests.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.TutorUserId, x.StudentUserId }).SingleAsync();
        var actedAsTutor = tutor && parties.TutorUserId == userId;
        db.UserNotifications.Add(new UserNotification { RecipientUserId = actedAsTutor ? parties.StudentUserId : parties.TutorUserId, Target = actedAsTutor ? NotificationTarget.StudentBookings : NotificationTarget.TutorBookings, Message = "A session request was cancelled." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "The session request was cancelled; no payment was handled.";
        return RedirectToAction(actedAsTutor ? nameof(Inbox) : nameof(MyRequests));
    }
    [HttpPost, Authorize(Roles = AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> Complete(int id, long expectedStartUnixSeconds, int expectedDurationMinutes, int expectedConversationVersion)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || expectedStartUnixSeconds < 1 || expectedDurationMinutes is < 1 or > 1440 || expectedConversationVersion < 1) return BadRequest();
        var now = DateTimeOffset.UtcNow;
        var nowSeconds = now.ToUnixTimeSeconds();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.BookingRequests.Where(x => x.Id == id && x.TutorUserId == userId && x.Status == BookingStatus.Accepted && x.StartUnixSeconds == expectedStartUnixSeconds && x.DurationMinutes == expectedDurationMinutes && x.ConversationVersion == expectedConversationVersion && x.StartUnixSeconds + x.DurationMinutes * 60L <= nowSeconds &&
            db.Users.Any(u => u.Id == userId && u.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor))))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Completed).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        var studentId = await db.BookingRequests.AsNoTracking().Where(x => x.Id == id && x.TutorUserId == userId).Select(x => x.StudentUserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = studentId, Target = NotificationTarget.StudentBookings, Message = "A tutor marked a session complete." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "The session was marked complete. No payment was handled."; return RedirectToAction(nameof(Inbox));
    }
}
