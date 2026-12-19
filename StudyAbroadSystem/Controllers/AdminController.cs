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
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? q)
    {
        q = q?.Trim();
        if (q?.Length > 100) q = q[..100];
        var query = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Email != null && x.Email.Contains(q));
        ViewBag.Query = q;
        var accounts = await query.OrderBy(x => x.Email).Take(50).ToListAsync();
        var ids = accounts.Select(x => x.Id).ToArray();
        ViewBag.AlumniProfiles = await db.AlumniProfiles.AsNoTracking().Where(x => ids.Contains(x.UserId)).ToDictionaryAsync(x => x.UserId);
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
        if (!ModelState.IsValid || (input.Role != AppRoles.Tutor && input.Role != AppRoles.Alumni)) return BadRequest();
        var target = await users.FindByIdAsync(input.UserId);
        if (target is null) return NotFound();
        if (!target.EmailConfirmed || !await roles.RoleExistsAsync(input.Role))
        {
            TempData["Notice"] = "The role could not be granted. The target must have a confirmed account and the role must exist.";
            return RedirectToAction(nameof(Index));
        }
        if (await users.IsInRoleAsync(target, input.Role))
        {
            TempData["Notice"] = "The account already has that role.";
            return RedirectToAction(nameof(Index));
        }
        await using var tx = await db.Database.BeginTransactionAsync();
        var result = await users.AddToRoleAsync(target, input.Role);
        if (!result.Succeeded) { TempData["Notice"] = "The role could not be granted."; return RedirectToAction(nameof(Index)); }
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = target.Id, Action = "Grant:" + input.Role });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = "The role was granted. The user may need to sign in again.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SetAlumniVerification(string userId, bool verified)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(userId) || userId.Length > 450) return BadRequest();
        if (verified && actor == userId) return Forbid();
        var profile = await db.AlumniProfiles.SingleOrDefaultAsync(x => x.UserId == userId);
        if (profile is null) return NotFound();
        if (verified)
        {
            var target = await users.FindByIdAsync(userId);
            if (target is null || !target.EmailConfirmed || !await users.IsInRoleAsync(target, AppRoles.Alumni))
            {
                TempData["Notice"] = "Verification requires a confirmed account with the Alumni role.";
                return RedirectToAction(nameof(Index));
            }
        }
        if (profile.IsVerifiedByAdmin == verified)
        {
            TempData["Notice"] = "The verification status was already set.";
            return RedirectToAction(nameof(Index));
        }
        await using var transaction = await db.Database.BeginTransactionAsync();
        profile.IsVerifiedByAdmin = verified;
        db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = actor, TargetUserId = userId, Action = verified ? "AlumniVerified" : "AlumniVerificationRemoved" });
        db.UserNotifications.Add(new UserNotification { RecipientUserId = userId, Target = NotificationTarget.AlumniProfile, Message = verified ? "An administrator marked your alumni profile as verified." : "An administrator removed your alumni verification." });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = "Alumni verification status was updated and recorded.";
        return RedirectToAction(nameof(Index));
    }

}
