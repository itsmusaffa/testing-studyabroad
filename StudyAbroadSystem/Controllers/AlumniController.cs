using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
public class AlumniController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(string? q)
    {
        var id = CurrentUserId;
        if (id is null) return Forbid();
        q = q?.Trim(); if (q?.Length > 100) q = q[..100];
        var query = db.AlumniProfiles.AsNoTracking().Where(x => x.IsDiscoverable && x.User.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == x.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.DisplayName.Contains(q));
        return View(new AlumniDirectoryPage
        {
            Query = q,
            Profiles = await query.OrderBy(x => x.DisplayName).Take(100).ToListAsync(),
            MyRequests = User.IsInRole(AppRoles.Student)
                ? await db.ConnectRequests.AsNoTracking().Where(x => x.StudentUserId == id).Include(x => x.Alumni).OrderByDescending(x => x.Id).Take(100).ToListAsync()
                : Array.Empty<ConnectRequest>()
        });
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Profile()
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        var profile = await db.AlumniProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id);
        return View(new AlumniProfileInput { DisplayName = profile?.DisplayName ?? "", Introduction = profile?.Introduction, IsDiscoverable = profile?.IsDiscoverable ?? false });
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Profile(AlumniProfileInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        input.DisplayName = input.DisplayName?.Trim() ?? "";
        input.Introduction = string.IsNullOrWhiteSpace(input.Introduction) ? null : input.Introduction.Trim();
        if (input.DisplayName.Length is 0 or > 100) ModelState.AddModelError(nameof(input.DisplayName), "Enter a display name of up to 100 characters.");
        if (input.Introduction?.Length > 500) ModelState.AddModelError(nameof(input.Introduction), "Introduction must be no more than 500 characters.");
        if (!ModelState.IsValid) return View(input);
        var profile = await db.AlumniProfiles.SingleOrDefaultAsync(x => x.UserId == id);
        if (profile is null) { profile = new AlumniProfile { UserId = id }; db.AlumniProfiles.Add(profile); }
        profile.DisplayName = input.DisplayName; profile.Introduction = input.Introduction; profile.IsDiscoverable = input.IsDiscoverable;
        await db.SaveChangesAsync(); TempData["Notice"] = "Your alumni profile was saved."; return RedirectToAction(nameof(Profile));
    }
    [HttpPost, Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> RequestConnection(string alumniUserId)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (string.IsNullOrWhiteSpace(alumniUserId) || alumniUserId.Length > 450 || alumniUserId == id) return BadRequest();
        try
        {
            var now = DateTimeOffset.UtcNow;
            await using var transaction = await db.Database.BeginTransactionAsync();
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [ConnectRequests]
                ([StudentUserId], [AlumniUserId], [Status], [CreatedAtUtc], [UpdatedAtUtc])
                SELECT {id}, p.[UserId], {(int)ConnectStatus.Pending}, {now}, {now}
                FROM [AlumniProfiles] AS p INNER JOIN [AspNetUsers] AS u ON u.[Id] = p.[UserId]
                WHERE p.[UserId] = {alumniUserId} AND p.[IsDiscoverable] = 1 AND u.[EmailConfirmed] = 1
                AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                            WHERE ur.[UserId] = p.[UserId] AND r.[Name] = {AppRoles.Alumni})");
            if (inserted != 1) return NotFound();
            db.UserNotifications.Add(new UserNotification { RecipientUserId = alumniUserId, Target = NotificationTarget.AlumniConnections, Message = "A student requested an alumni connection." });
            await db.SaveChangesAsync(); await transaction.CommitAsync();
            TempData["Notice"] = "Your request was sent within this application.";
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067)
        {
            if (!await db.ConnectRequests.AsNoTracking().AnyAsync(x => x.StudentUserId == id && x.AlumniUserId == alumniUserId && (x.Status == ConnectStatus.Pending || x.Status == ConnectStatus.Accepted))) throw;
            TempData["Notice"] = "A pending or accepted connection already exists.";
        }
        return RedirectToAction(nameof(Index));
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Inbox()
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        return View(await db.ConnectRequests.AsNoTracking().Where(x => x.AlumniUserId == id).OrderByDescending(x => x.Id).Take(100).ToListAsync());
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Respond(int id, ConnectStatus decision)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (decision != ConnectStatus.Accepted && decision != ConnectStatus.Declined)) return BadRequest();
        var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.ConnectRequests.Where(x => x.Id == id && x.AlumniUserId == userId && x.Status == ConnectStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, decision).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        var studentId = await db.ConnectRequests.AsNoTracking().Where(x => x.Id == id && x.AlumniUserId == userId).Select(x => x.StudentUserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = studentId, Target = NotificationTarget.StudentConnections, Message = decision == ConnectStatus.Accepted ? "An alumni connection request was accepted." : "An alumni connection request was declined." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "Connection request updated."; return RedirectToAction(nameof(Inbox));
    }
    [HttpPost, Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> Cancel(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.ConnectRequests.Where(x => x.Id == id && x.StudentUserId == userId && x.Status == ConnectStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConnectStatus.Cancelled).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        var alumniId = await db.ConnectRequests.AsNoTracking().Where(x => x.Id == id && x.StudentUserId == userId).Select(x => x.AlumniUserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = alumniId, Target = NotificationTarget.AlumniConnections, Message = "A student cancelled a connection request." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "Connection request cancelled."; return RedirectToAction(nameof(Index));
    }
    [HttpPost, Authorize(Roles = AppRoles.Student + "," + AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Disconnect(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var student = User.IsInRole(AppRoles.Student); var alumni = User.IsInRole(AppRoles.Alumni); var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.ConnectRequests.Where(x => x.Id == id && x.Status == ConnectStatus.Accepted && ((student && x.StudentUserId == userId) || (alumni && x.AlumniUserId == userId)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConnectStatus.Cancelled).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        var parties = await db.ConnectRequests.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.StudentUserId, x.AlumniUserId }).SingleAsync();
        var isStudent = parties.StudentUserId == userId;
        db.UserNotifications.Add(new UserNotification { RecipientUserId = isStudent ? parties.AlumniUserId : parties.StudentUserId, Target = isStudent ? NotificationTarget.AlumniConnections : NotificationTarget.StudentConnections, Message = "An alumni connection was disconnected." });
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        TempData["Notice"] = "The connection was disconnected. Existing messages are retained but no longer accessible in this conversation.";
        return RedirectToAction(isStudent ? nameof(Index) : nameof(Inbox));
    }

}
