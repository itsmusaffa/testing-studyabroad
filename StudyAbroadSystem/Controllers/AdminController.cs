using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? q, string? afterId = null)
    {
        if (!ModelState.IsValid || (afterId is not null && (afterId.Length == 0 || afterId.Length > 450))) return BadRequest();
        q = q?.Trim();
        if (q?.Length > 100) q = q[..100];
        var query = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Email != null && x.Email.Contains(q));
        // An ID cursor gives a deterministic order even for duplicate or missing
        // email addresses; new accounts may appear on either side of the cursor.
        if (afterId is not null) query = query.Where(x => string.Compare(x.Id, afterId) > 0);
        ViewBag.Query = q;
        ViewBag.HasCursor = afterId is not null;
        var accounts = await query.OrderBy(x => x.Id).Take(51)
            .Select(x => new AdminAccountRow { Id = x.Id, Email = x.Email, EmailConfirmed = x.EmailConfirmed }).ToListAsync();
        var hasMore = accounts.Count > 50;
        if (hasMore) accounts.RemoveAt(50);
        ViewBag.NextAfterId = hasMore ? accounts[^1].Id : null;
        var ids = accounts.Select(x => x.Id).ToArray();
        ViewBag.AlumniProfiles = await db.AlumniProfiles.AsNoTracking().Where(x => ids.Contains(x.UserId)).ToDictionaryAsync(x => x.UserId);
        ViewBag.TutorProfiles = await db.TutorProfiles.AsNoTracking().Where(x => ids.Contains(x.UserId)).ToDictionaryAsync(x => x.UserId);
        var latestIds = db.TutorRateDecisions.Where(x => ids.Contains(x.TutorUserId)).GroupBy(x => x.TutorUserId).Select(group => group.Max(x => x.Id));
        ViewBag.TutorRates = await db.TutorRateDecisions.AsNoTracking().Where(x => latestIds.Contains(x.Id)).ToDictionaryAsync(x => x.TutorUserId);
        return View(accounts);
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] public async Task<IActionResult> Audit(long? beforeId = null)
    {
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.AdminAuditEntries.AsNoTracking().AsQueryable();
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var entries = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = entries.Count > 100;
        if (hasMore) entries.RemoveAt(100);
        return View(new AdminAuditPage { Entries = entries, NextBeforeId = hasMore ? entries[^1].Id : null });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> GrantRole(RoleGrantInput input)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null) return Forbid();
        // Admin elevation and role removal are deliberately not supported by this action.
        if (!ModelState.IsValid || !input.Confirm || string.IsNullOrWhiteSpace(input.UserId) || input.UserId.Length > 450 || (input.Role != AppRoles.Tutor && input.Role != AppRoles.Alumni)) return BadRequest();
        if (!await roles.RoleExistsAsync(input.Role)) { TempData["Notice"] = "The role is unavailable."; return RedirectToAction(nameof(Index)); }
        await using var tx = await db.Database.BeginTransactionAsync();
        // The INSERT rechecks confirmation and the exact permitted role in the database;
        // duplicate requests do not change the security stamp or create duplicate audits.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [AspNetUserRoles] ([UserId], [RoleId])
            SELECT u.[Id], r.[Id] FROM [AspNetUsers] AS u CROSS JOIN [AspNetRoles] AS r
            WHERE u.[Id] = {input.UserId} AND u.[EmailConfirmed] = 1 AND r.[Name] = {input.Role}
            ON CONFLICT([UserId], [RoleId]) DO NOTHING");
        if (inserted != 1)
        {
            if (!await db.Users.AsNoTracking().AnyAsync(x => x.Id == input.UserId)) return NotFound();
            TempData["Notice"] = "The role was already assigned, or the target is no longer eligible.";
            return RedirectToAction(nameof(Index));
        }
        var target = await users.FindByIdAsync(input.UserId);
        if (target is null) return NotFound();
        var stamp = await users.UpdateSecurityStampAsync(target);
        if (!stamp.Succeeded) { TempData["Notice"] = "The role could not be granted safely."; return RedirectToAction(nameof(Index)); }
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = target.Id, Action = "Grant:" + input.Role });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = "The role was granted and existing sign-ins invalidated. The user must sign in again.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> RemoveRole(string? userId, string? role, bool confirm)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(userId) || userId.Length > 450 || !confirm || (role != AppRoles.Tutor && role != AppRoles.Alumni)) return BadRequest();
        if (userId == actor) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var target = await users.FindByIdAsync(userId);
        if (target is null) return NotFound();
        if (!await users.IsInRoleAsync(target, role))
        {
            TempData["Notice"] = "The account does not have that role.";
            return RedirectToAction(nameof(Index));
        }
        // Existing commitments must be resolved by participants first; do not silently
        // cancel bookings, disconnect people, delete drafts or mutate payment records.
        var hasOpenWork = role == AppRoles.Tutor
            ? await db.BookingRequests.AnyAsync(x => x.TutorUserId == userId && (x.Status == BookingStatus.Pending || x.Status == BookingStatus.Accepted)) ||
              await db.SopReviewRequests.AnyAsync(x => x.TutorUserId == userId && (x.Status == SopReviewStatus.Pending || x.Status == SopReviewStatus.Accepted || x.Status == SopReviewStatus.Completed))
            : await db.ConnectRequests.AnyAsync(x => x.AlumniUserId == userId && (x.Status == ConnectStatus.Pending || x.Status == ConnectStatus.Accepted));
        if (hasOpenWork)
        {
            TempData["Notice"] = "Role removal is blocked while active bookings, reviews or connections remain. Participants must resolve them first.";
            return RedirectToAction(nameof(Index));
        }
        var result = await users.RemoveFromRoleAsync(target, role);
        if (!result.Succeeded) { TempData["Notice"] = "The role could not be removed."; return RedirectToAction(nameof(Index)); }
        var stamp = await users.UpdateSecurityStampAsync(target);
        if (!stamp.Succeeded) { TempData["Notice"] = "The role could not be removed safely."; return RedirectToAction(nameof(Index)); }
        if (role == AppRoles.Tutor)
        {
            await db.TutorProfiles.Where(x => x.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDiscoverable, false));
            var latest = await db.TutorRateDecisions.AsNoTracking().Where(x => x.TutorUserId == userId).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
            if (latest?.HourlyRateBdt is not null)
            {
                db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = userId, ActorUserId = actor, HourlyRateBdt = null });
                db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = userId, Action = "TutorRateRevoked" });
            }
        }
        else
        {
            await db.AlumniProfiles.Where(x => x.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDiscoverable, false).SetProperty(x => x.IsVerifiedByAdmin, false));
        }
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = userId, Action = "Remove:" + role });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = "The role was removed, the profile hidden and existing sign-ins invalidated. Historical records remain.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SetTutorRate(string? userId, long? expectedDecisionId, bool? approve, int? hourlyRateBdt, bool confirm)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(userId) || userId.Length > 450 || expectedDecisionId is null or < 0 || approve is null || !confirm) return BadRequest();
        if (actor == userId) return Forbid();
        if ((approve.Value && (hourlyRateBdt is null or < 1 or > 1000000)) || (!approve.Value && hourlyRateBdt.HasValue)) return BadRequest();
        // The insertion checks the current decision and tutor eligibility atomically.
        // A null rate is an explicit revocation, not a zero-price approval.
        var now = DateTimeOffset.UtcNow;
        var rate = approve.Value ? hourlyRateBdt : null;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [TutorRateDecisions] ([TutorUserId], [ActorUserId], [HourlyRateBdt], [CreatedAtUtc])
            SELECT t.[UserId], {actor}, {rate}, {now} FROM [TutorProfiles] AS t
            INNER JOIN [AspNetUsers] AS u ON u.[Id] = t.[UserId]
            WHERE t.[UserId] = {userId} AND u.[EmailConfirmed] = 1
            AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                        WHERE ur.[UserId] = t.[UserId] AND r.[Name] = {AppRoles.Tutor})
            AND COALESCE((SELECT MAX(d.[Id]) FROM [TutorRateDecisions] AS d WHERE d.[TutorUserId] = t.[UserId]), 0) = {expectedDecisionId.Value}");
        if (inserted != 1)
        {
            TempData["Notice"] = "The tutor or decision is unavailable or changed. Refresh and review it before trying again.";
            return RedirectToAction(nameof(Index));
        }
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = userId, Action = approve.Value ? "TutorRateApproved" : "TutorRateRevoked" });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = approve.Value ? "The fictional sandbox planning rate was approved. No payment was created." : "The sandbox planning rate was revoked. No payment was changed.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SetAlumniVerification(string userId, bool verified, bool confirm)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null) return Forbid();
        if (!ModelState.IsValid || !confirm || string.IsNullOrWhiteSpace(userId) || userId.Length > 450) return BadRequest();
        if (verified && actor == userId) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var candidates = db.AlumniProfiles.Where(x => x.UserId == userId && x.IsVerifiedByAdmin != verified);
        // Approval eligibility is checked in the UPDATE, not only in an earlier read.
        // Removing a badge remains possible even if the account or role became ineligible.
        if (verified)
            candidates = candidates.Where(x => x.User.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == x.UserId &&
                db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)));
        var changed = await candidates.ExecuteUpdateAsync(s => s.SetProperty(x => x.IsVerifiedByAdmin, verified));
        if (changed != 1)
        {
            if (!await db.AlumniProfiles.AsNoTracking().AnyAsync(x => x.UserId == userId)) return NotFound();
            TempData["Notice"] = "The profile was already in that state, or the account is no longer eligible. Refresh before trying again.";
            return RedirectToAction(nameof(Index));
        }
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = userId, Action = verified ? "AlumniVerified" : "AlumniVerificationRemoved" });
        db.UserNotifications.Add(new UserNotification { RecipientUserId = userId, Target = NotificationTarget.AlumniProfile, Message = verified ? "An administrator marked your alumni profile as verified." : "An administrator removed your alumni verification." });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = "Alumni verification status was updated and recorded.";
        return RedirectToAction(nameof(Index));
    }

}
