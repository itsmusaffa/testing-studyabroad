using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

// Student access is enforced by the server; ownership is checked in each action.
[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class StudentController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var profile = await db.StudentProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId);
        return View(new StudentProfileInput { DisplayName = profile?.DisplayName ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(StudentProfileInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        input.DisplayName = input.DisplayName?.Trim() ?? "";
        if (input.DisplayName.Length == 0) ModelState.AddModelError(nameof(input.DisplayName), "Enter a display name.");
        if (input.DisplayName.Length > 100) ModelState.AddModelError(nameof(input.DisplayName), "Display name must be no more than 100 characters.");
        if (!ModelState.IsValid) return View(input);
        var profile = await db.StudentProfiles.SingleOrDefaultAsync(x => x.UserId == userId);
        if (profile is null) db.StudentProfiles.Add(new StudentProfile { UserId = userId, DisplayName = input.DisplayName });
        else profile.DisplayName = input.DisplayName;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Your profile was saved.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Shortlist()
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var entries = await db.UniversityShortlistEntries.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Include(x => x.University).ThenInclude(x => x.Country)
            .OrderBy(x => x.University.Name).ToListAsync();
        return View(new ShortlistPage { Entries = entries });
    }

    [HttpGet]
    public async Task<IActionResult> Compare(int? afterId = null)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || (afterId.HasValue && afterId.Value < 1)) return BadRequest();
        var query = db.Universities.AsNoTracking()
            .Where(u => db.UniversityShortlistEntries.Any(x => x.UserId == userId && x.UniversityId == u.Id));
        if (afterId.HasValue) query = query.Where(u => u.Id > afterId.Value);
        var universities = await query.Include(x => x.Country).Include(x => x.Programmes).Include(x => x.Scholarships)
            .OrderBy(x => x.Id).Take(21).AsSplitQuery().ToListAsync();
        var hasMore = universities.Count > 20;
        if (hasMore) universities.RemoveAt(20);
        return View(new ShortlistComparisonPage { Universities = universities, AfterId = afterId, NextAfterId = hasMore ? universities[^1].Id : null });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToShortlist(int universityId)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!await db.Universities.AnyAsync(x => x.Id == universityId)) return NotFound();
        if (!await db.UniversityShortlistEntries.AnyAsync(x => x.UserId == userId && x.UniversityId == universityId))
        {
            db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = userId, UniversityId = universityId });
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
            {
                // A concurrent request may have inserted the same pair. Do not hide other failures.
                if (!await db.UniversityShortlistEntries.AsNoTracking().AnyAsync(x => x.UserId == userId && x.UniversityId == universityId)) throw;
            }
        }
        TempData["Notice"] = "The institution is on your shortlist.";
        return RedirectToAction(nameof(Shortlist));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromShortlist(int id)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var entry = await db.UniversityShortlistEntries.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (entry is null) return NotFound();
        db.UniversityShortlistEntries.Remove(entry);
        await db.SaveChangesAsync();
        TempData["Notice"] = "The institution was removed from your shortlist.";
        return RedirectToAction(nameof(Shortlist));
    }
}
