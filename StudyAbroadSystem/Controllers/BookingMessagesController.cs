using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

// Fictional text only. No email, payment or meeting service is involved.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BookingMessagesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet, Authorize(Roles = AppRoles.Student + "," + AppRoles.Tutor)]
    public async Task<IActionResult> Thread(int id, long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var tutor = User.IsInRole(AppRoles.Tutor);
        // Re-evaluate the current database role and confirmation as well as the cookie claim.
        var eligible = db.BookingRequests.AsNoTracking().Where(b => b.Id == id && b.Status == BookingStatus.Accepted &&
            ((student && b.StudentUserId == userId && b.Student.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == userId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Student))) ||
             (tutor && b.TutorUserId == userId && b.Tutor.User.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == userId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor)))));
        var version = await eligible.Select(b => (int?)b.ConversationVersion).SingleOrDefaultAsync();
        if (!version.HasValue) return NotFound();
        // Recheck accepted status, membership and the same version at read time.
        var query = db.BookingMessages.AsNoTracking().Where(m => m.BookingRequestId == id && m.ConversationVersion == version.Value &&
            eligible.Any(b => b.Id == m.BookingRequestId && b.ConversationVersion == version.Value));
        if (beforeId.HasValue) query = query.Where(m => m.Id < beforeId.Value);
        var messages = await query.OrderByDescending(m => m.Id).Take(101).ToListAsync();
        var hasMore = messages.Count > 100;
        if (hasMore) messages.RemoveAt(100);
        return View(new BookingConversationPage { BookingId = id, ConversationVersion = version.Value, CurrentUserId = userId, Messages = messages,
            BeforeId = beforeId, NextBeforeId = hasMore ? messages[^1].Id : null });
    }

    [HttpPost, Authorize(Roles = AppRoles.Student + "," + AppRoles.Tutor), ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int bookingId, int expectedConversationVersion, string? body)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        body = body?.Trim() ?? "";
        if (!ModelState.IsValid || bookingId < 1 || expectedConversationVersion < 1 || body.Length is 0 or > 2000) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var tutor = User.IsInRole(AppRoles.Tutor);
        var now = DateTimeOffset.UtcNow;
        // Both the message and its generic notice commit together, or neither does.
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Participant, accepted state, current role and confirmation are checked at insertion.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [BookingMessages]
            ([BookingRequestId], [ConversationVersion], [SenderUserId], [Body], [CreatedAtUtc])
            SELECT b.[Id], b.[ConversationVersion], {userId}, {body}, {now} FROM [BookingRequests] AS b
            INNER JOIN [AspNetUsers] AS u ON u.[Id] = {userId} AND u.[EmailConfirmed] = 1
            WHERE b.[Id] = {bookingId} AND b.[Status] = {(int)BookingStatus.Accepted} AND b.[ConversationVersion] = {expectedConversationVersion}
              AND (({student} AND b.[StudentUserId] = {userId} AND EXISTS
                    (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId] WHERE ur.[UserId] = {userId} AND r.[Name] = {AppRoles.Student}))
                OR ({tutor} AND b.[TutorUserId] = {userId} AND EXISTS
                    (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId] WHERE ur.[UserId] = {userId} AND r.[Name] = {AppRoles.Tutor})))");
        if (inserted != 1) return NotFound();
        var parties = await db.BookingRequests.AsNoTracking()
            .Where(b => b.Id == bookingId).Select(b => new { b.StudentUserId, b.TutorUserId }).SingleAsync();
        var senderIsStudent = parties.StudentUserId == userId;
        db.UserNotifications.Add(new UserNotification
        {
            RecipientUserId = senderIsStudent ? parties.TutorUserId : parties.StudentUserId,
            Target = senderIsStudent ? NotificationTarget.TutorBookings : NotificationTarget.StudentBookings,
            Message = "You received a fictional session message."
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = "Your fictional message and an in-app notice were sent. No email was sent.";
        return RedirectToAction(nameof(Thread), new { id = bookingId });
    }

    // Sender can remove their own retained messages even if a booking closes or a role is removed.
    [HttpGet] public async Task<IActionResult> MySent(long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.BookingMessages.AsNoTracking().Where(m => m.SenderUserId == userId &&
            (m.Booking.StudentUserId == userId || m.Booking.TutorUserId == userId));
        if (beforeId.HasValue) query = query.Where(m => m.Id < beforeId.Value);
        var messages = await query.OrderByDescending(m => m.Id).Take(101).ToListAsync();
        var hasMore = messages.Count > 100;
        if (hasMore) messages.RemoveAt(100);
        return View(new OwnBookingMessagesPage { Messages = messages, BeforeId = beforeId, NextBeforeId = hasMore ? messages[^1].Id : null });
    }

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(long id, bool confirm, long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !confirm || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var deleted = await db.BookingMessages.Where(m => m.Id == id && m.SenderUserId == userId &&
            (m.Booking.StudentUserId == userId || m.Booking.TutorUserId == userId)).ExecuteDeleteAsync();
        if (deleted != 1) return NotFound();
        TempData["Notice"] = "Your message was removed for both participants. Notices, copies and backups are not removed.";
        return RedirectToAction(nameof(MySent), new { beforeId });
    }
}
