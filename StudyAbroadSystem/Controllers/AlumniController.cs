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
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AlumniController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(string? q, int? beforeId = null, string? afterProfileId = null)
    {
        var id = CurrentUserId;
        if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1) ||
            (afterProfileId is not null && (string.IsNullOrWhiteSpace(afterProfileId) || afterProfileId.Length > 450))) return BadRequest();
        q = q?.Trim(); if (q?.Length > 100) q = q[..100];
        var query = db.AlumniProfiles.AsNoTracking().Where(x => x.IsDiscoverable && x.User.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == x.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.DisplayName.Contains(q));
        // Profile ID order is stable across name edits and is not a ranking.
        if (afterProfileId is not null) query = query.Where(x => string.Compare(x.UserId, afterProfileId) > 0);
        var profiles = await query.OrderBy(x => x.UserId).Take(101).ToListAsync();
        var hasMoreProfiles = profiles.Count > 100;
        if (hasMoreProfiles) profiles.RemoveAt(100);
        var requests = new List<ConnectRequest>();
        if (User.IsInRole(AppRoles.Student))
        {
            var requestQuery = db.ConnectRequests.AsNoTracking().Where(x => x.StudentUserId == id);
            if (beforeId.HasValue) requestQuery = requestQuery.Where(x => x.Id < beforeId.Value);
            requests = await requestQuery.Include(x => x.Alumni).OrderByDescending(x => x.Id).Take(101).ToListAsync();
        }
        var hasMore = requests.Count > 100;
        if (hasMore) requests.RemoveAt(100);
        return View(new AlumniDirectoryPage { Query = q, Profiles = profiles, MyRequests = requests,
            AfterProfileId = afterProfileId, NextAfterProfileId = hasMoreProfiles ? profiles[^1].UserId : null,
            BeforeId = beforeId, NextBeforeId = hasMore ? requests[^1].Id : null });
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
        // Do not let an in-flight stale role claim restore visibility after role removal.
        // The administrator verification flag is never set by this profile write.
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [AlumniProfiles]
            ([UserId], [DisplayName], [Introduction], [IsDiscoverable], [IsVerifiedByAdmin])
            SELECT u.[Id], {input.DisplayName}, {input.Introduction}, {input.IsDiscoverable}, 0
            FROM [AspNetUsers] AS u WHERE u.[Id] = {id} AND u.[EmailConfirmed] = 1
              AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                          WHERE ur.[UserId] = u.[Id] AND r.[Name] = {AppRoles.Alumni})
            ON CONFLICT([UserId]) DO UPDATE SET [DisplayName] = excluded.[DisplayName], [Introduction] = excluded.[Introduction],
                [IsDiscoverable] = excluded.[IsDiscoverable]");
        if (changed != 1) return Forbid();
        TempData["Notice"] = "Your alumni profile was saved."; return RedirectToAction(nameof(Profile));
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
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Inbox(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.ConnectRequests.AsNoTracking().Where(x => x.AlumniUserId == id);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var requests = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = requests.Count > 100;
        if (hasMore) requests.RemoveAt(100);
        return View(new AlumniInboxPage { Requests = requests, BeforeId = beforeId, NextBeforeId = hasMore ? requests[^1].Id : null });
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
