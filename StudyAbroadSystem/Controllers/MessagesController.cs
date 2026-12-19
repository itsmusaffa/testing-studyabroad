using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

// Conversations are limited to the two participants of a currently accepted connection.
[Authorize(Roles = AppRoles.Student + "," + AppRoles.Alumni)]
public class MessagesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Thread(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni);
        var permitted = await db.ConnectRequests.AsNoTracking().AnyAsync(x => x.Id == id && x.Status == ConnectStatus.Accepted && ((student && x.StudentUserId == userId) || (alumni && x.AlumniUserId == userId)));
        if (!permitted) return NotFound();
        // Only the latest 200 messages are loaded. Earlier messages are retained, not deleted.
        var messages = await db.ConnectionMessages.AsNoTracking()
            .Where(x => x.ConnectRequestId == id && x.Connection.Status == ConnectStatus.Accepted && ((student && x.Connection.StudentUserId == userId) || (alumni && x.Connection.AlumniUserId == userId)))
            .OrderByDescending(x => x.Id).Take(200).ToListAsync();
        messages.Reverse();
        return View(new ConversationPage { ConnectionId = id, CurrentUserId = userId, Messages = messages });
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
