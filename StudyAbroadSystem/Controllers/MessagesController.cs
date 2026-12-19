using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

// Conversations are limited to the two participants of a currently accepted connection.
[Authorize(Roles = AppRoles.Student + "," + AppRoles.Alumni)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MessagesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Thread(int id, long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni);
        var permitted = await db.ConnectRequests.AsNoTracking().AnyAsync(x => x.Id == id && x.Status == ConnectStatus.Accepted && ((student && x.StudentUserId == userId) || (alumni && x.AlumniUserId == userId)));
        if (!permitted) return NotFound();
        // Keyset pagination keeps new messages from shifting older pages; every query
        // independently rechecks the connection, participant and accepted state.
        var query = db.ConnectionMessages.AsNoTracking()
            .Where(x => x.ConnectRequestId == id && x.Connection.Status == ConnectStatus.Accepted && ((student && x.Connection.StudentUserId == userId) || (alumni && x.Connection.AlumniUserId == userId)));
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var messages = await query.OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasOlder = messages.Count > 200;
        if (hasOlder) messages.RemoveAt(200);
        messages.Reverse();
        return View(new ConversationPage { ConnectionId = id, CurrentUserId = userId, Messages = messages,
            OlderBeforeId = hasOlder ? messages[0].Id : null, CurrentBeforeId = beforeId, IsOlderPage = beforeId.HasValue });
    }
    [HttpGet] public async Task<IActionResult> Download(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni);
        var permitted = await db.ConnectRequests.AsNoTracking().AnyAsync(x => x.Id == id && x.Status == ConnectStatus.Accepted &&
            ((student && x.StudentUserId == userId) || (alumni && x.AlumniUserId == userId)));
        if (!permitted) return NotFound();
        // The message query repeats the authorization predicates. Downloads are bounded;
        // previously downloaded copies are outside the application's control.
        var messages = await db.ConnectionMessages.AsNoTracking().Where(x => x.ConnectRequestId == id && x.Connection.Status == ConnectStatus.Accepted &&
            ((student && x.Connection.StudentUserId == userId) || (alumni && x.Connection.AlumniUserId == userId)))
            .OrderByDescending(x => x.Id).Take(200).Select(x => new { x.SenderUserId, x.Body }).ToListAsync();
        messages.Reverse();
        var text = new StringBuilder("Fictional connection messages — latest 200 at most. User-authored content.\n\n");
        foreach (var message in messages)
            text.Append(message.SenderUserId == userId ? "You:\n" : "Other participant:\n").Append(message.Body).Append("\n\n");
        return File(Encoding.UTF8.GetBytes(text.ToString()), "text/plain; charset=utf-8", "fictional-connection-messages.txt");
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int connectionId, long messageId, bool confirm, long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || connectionId < 1 || messageId < 1 || !confirm || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni);
        // Sender, connection, participant and current accepted state are checked in the DELETE.
        var deleted = await db.ConnectionMessages.Where(x => x.Id == messageId && x.ConnectRequestId == connectionId && x.SenderUserId == userId &&
            x.Connection.Status == ConnectStatus.Accepted && ((student && x.Connection.StudentUserId == userId) || (alumni && x.Connection.AlumniUserId == userId)))
            .ExecuteDeleteAsync();
        if (deleted != 1) return NotFound();
        TempData["Notice"] = "Your message was removed from this conversation for both participants. Copies, notifications and backups are not removed.";
        return RedirectToAction(nameof(Thread), new { id = connectionId, beforeId });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Send(MessageInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        input.Body = input.Body?.Trim() ?? "";
        if (input.ConnectionId < 1 || input.Body.Length is 0 or > 2000 || !ModelState.IsValid)
        {
            TempData["Notice"] = "Enter a message of up to 2,000 characters.";
            return input.ConnectionId > 0 ? RedirectToAction(nameof(Thread), new { id = input.ConnectionId }) : BadRequest();
        }
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = DateTimeOffset.UtcNow;
        // The INSERT itself rechecks the current connection and actor, avoiding a separate
        // authorisation read followed by an unguarded write if a connection is disconnected.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [ConnectionMessages] ([ConnectRequestId], [SenderUserId], [Body], [CreatedAtUtc])
            SELECT [Id], {userId}, {input.Body}, {now} FROM [ConnectRequests]
            WHERE [Id] = {input.ConnectionId} AND [Status] = {(int)ConnectStatus.Accepted}
            AND (({student} AND [StudentUserId] = {userId}) OR ({alumni} AND [AlumniUserId] = {userId}))");
        if (inserted != 1) return NotFound();
        var connection = await db.ConnectRequests.AsNoTracking().SingleAsync(x => x.Id == input.ConnectionId);
        var senderIsStudent = connection.StudentUserId == userId;
        db.UserNotifications.Add(new UserNotification
        {
            RecipientUserId = senderIsStudent ? connection.AlumniUserId : connection.StudentUserId,
            Target = senderIsStudent ? NotificationTarget.AlumniConnections : NotificationTarget.StudentConnections,
            Message = "You received a message from an accepted connection."
        });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        return RedirectToAction(nameof(Thread), new { id = input.ConnectionId });
    }
}
