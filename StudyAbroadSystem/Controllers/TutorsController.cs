using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TutorsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(string? q, string? afterUserId = null)
    {
        if (!ModelState.IsValid || (afterUserId is not null && (string.IsNullOrWhiteSpace(afterUserId) || afterUserId.Length > 450))) return BadRequest();
        q = q?.Trim(); if (q?.Length > 100) q = q[..100];
        var profiles = db.TutorProfiles.AsNoTracking().Where(x => x.IsDiscoverable && x.User.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == x.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor)));
        if (!string.IsNullOrWhiteSpace(q)) profiles = profiles.Where(x => x.DisplayName.Contains(q));
        // IDs are stable across display-name edits; this order is not a ranking.
        if (afterUserId is not null) profiles = profiles.Where(x => string.Compare(x.UserId, afterUserId) > 0);
        var page = await profiles.OrderBy(x => x.UserId).Take(101).ToListAsync();
        var hasMore = page.Count > 100;
        if (hasMore) page.RemoveAt(100);
        return View(new TutorDirectoryPage { Query = q, Profiles = page, AfterUserId = afterUserId,
            NextAfterUserId = hasMore ? page[^1].UserId : null });
    }
    [HttpGet, Authorize(Roles = AppRoles.Tutor)] public async Task<IActionResult> Profile()
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        var p = await db.TutorProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id);
        return View(new TutorProfileInput { DisplayName = p?.DisplayName ?? "", Expertise = p?.Expertise, HourlyRateBdt = p?.HourlyRateBdt, IsDiscoverable = p?.IsDiscoverable ?? false });
    }
    [HttpPost, Authorize(Roles = AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> Profile(TutorProfileInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        input.DisplayName = input.DisplayName?.Trim() ?? "";
        input.Expertise = string.IsNullOrWhiteSpace(input.Expertise) ? null : input.Expertise.Trim();
        if (input.DisplayName.Length is 0 or > 100) ModelState.AddModelError(nameof(input.DisplayName), "Enter a display name of up to 100 characters.");
        if (input.Expertise?.Length > 500) ModelState.AddModelError(nameof(input.Expertise), "Expertise must be no more than 500 characters.");
        if (input.HourlyRateBdt < 0) ModelState.AddModelError(nameof(input.HourlyRateBdt), "The rate cannot be negative.");
        if (!ModelState.IsValid) return View(input);
        // Eligibility is checked in the same SQLite write, including after role removal.
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [TutorProfiles]
            ([UserId], [DisplayName], [Expertise], [HourlyRateBdt], [IsDiscoverable])
            SELECT u.[Id], {input.DisplayName}, {input.Expertise}, {input.HourlyRateBdt}, {input.IsDiscoverable}
            FROM [AspNetUsers] AS u WHERE u.[Id] = {id} AND u.[EmailConfirmed] = 1
              AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                          WHERE ur.[UserId] = u.[Id] AND r.[Name] = {AppRoles.Tutor})
            ON CONFLICT([UserId]) DO UPDATE SET [DisplayName] = excluded.[DisplayName], [Expertise] = excluded.[Expertise],
                [HourlyRateBdt] = excluded.[HourlyRateBdt], [IsDiscoverable] = excluded.[IsDiscoverable]");
        if (changed != 1) return Forbid();
        TempData["Notice"] = "Your tutor profile was saved."; return RedirectToAction(nameof(Profile));
    }
}
