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
    private static bool ValidProfileKey(string? key) => key is { Length: 32 } && key.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    private async Task<StudentProfileInput> WithCountries(StudentProfileInput input)
    {
        input.Countries = await db.Countries.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new StudentCountryOption(x.Id, x.Name)).ToListAsync();
        return input;
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var profile = await db.StudentProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId);
        return View(await WithCountries(new StudentProfileInput { DisplayName = profile?.DisplayName ?? "", SubjectInterest = profile?.SubjectInterest,
            StudyLevel = profile?.StudyLevel, PreferredCountryId = profile?.PreferredCountryId, ExpectedProfileKey = profile?.ProfileKey, ExpectedRevision = profile?.Revision ?? 0 }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(StudentProfileInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        input.DisplayName = input.DisplayName?.Trim() ?? "";
        input.SubjectInterest = string.IsNullOrWhiteSpace(input.SubjectInterest) ? null : input.SubjectInterest.Trim();
        input.StudyLevel = string.IsNullOrWhiteSpace(input.StudyLevel) ? null : input.StudyLevel.Trim();
        if (input.DisplayName.Length == 0) ModelState.AddModelError(nameof(input.DisplayName), "Enter a display name.");
        if (input.DisplayName.Length > 100) ModelState.AddModelError(nameof(input.DisplayName), "Display name must be no more than 100 characters.");
        if (input.SubjectInterest?.Length > 100) ModelState.AddModelError(nameof(input.SubjectInterest), "Subject interest must be no more than 100 characters.");
        if (input.StudyLevel is not (null or "Undergraduate" or "Masters" or "Doctoral" or "Undecided")) ModelState.AddModelError(nameof(input.StudyLevel), "Choose a listed study level.");
        if (input.PreferredCountryId.HasValue && (input.PreferredCountryId.Value < 1 || !await db.Countries.AsNoTracking().AnyAsync(x => x.Id == input.PreferredCountryId.Value)))
            ModelState.AddModelError(nameof(input.PreferredCountryId), "Choose a listed country.");
        if (input.ExpectedRevision < 0 || input.ExpectedRevision == int.MaxValue || (input.ExpectedRevision > 0 && !ValidProfileKey(input.ExpectedProfileKey))) ModelState.AddModelError("", "The profile version is invalid. Reopen the profile before saving.");
        if (!ModelState.IsValid) return View(await WithCountries(input));
        if (input.ExpectedRevision == 0)
        {
            // A concurrent first save is not allowed to overwrite a newly created profile.
            var profile = new StudentProfile { UserId = userId, DisplayName = input.DisplayName, SubjectInterest = input.SubjectInterest, StudyLevel = input.StudyLevel, PreferredCountryId = input.PreferredCountryId };
            db.StudentProfiles.Add(profile);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 })
            {
                db.Entry(profile).State = EntityState.Detached;
                if (!await db.StudentProfiles.AsNoTracking().AnyAsync(x => x.UserId == userId)) throw;
                ModelState.AddModelError("", "Your profile was created elsewhere. Copy your entries, then reopen it before saving.");
                return View(await WithCountries(input));
            }
        }
        else
        {
            var changed = await db.StudentProfiles.Where(x => x.UserId == userId && x.ProfileKey == input.ExpectedProfileKey && x.Revision == input.ExpectedRevision)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.DisplayName, input.DisplayName)
                    .SetProperty(x => x.SubjectInterest, input.SubjectInterest).SetProperty(x => x.StudyLevel, input.StudyLevel)
                    .SetProperty(x => x.PreferredCountryId, input.PreferredCountryId).SetProperty(x => x.Revision, x => x.Revision + 1));
            if (changed != 1)
            {
                ModelState.AddModelError("", "Your profile changed or is unavailable. Copy your entries, then reopen it before saving.");
                return View(await WithCountries(input));
            }
        }
        TempData["Notice"] = "Your fictional profile was saved. It is not an admissions assessment.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProfile(string? expectedProfileKey, int expectedRevision, bool confirm)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || !ValidProfileKey(expectedProfileKey) || expectedRevision < 1 || !confirm) return BadRequest();
        var deleted = await db.StudentProfiles.Where(x => x.UserId == userId && x.ProfileKey == expectedProfileKey && x.Revision == expectedRevision).ExecuteDeleteAsync();
        if (deleted != 1)
        {
            if (!await db.StudentProfiles.AsNoTracking().AnyAsync(x => x.UserId == userId)) return NotFound();
            TempData["Notice"] = "Your profile changed elsewhere and was not deleted. Review it before trying again.";
            return RedirectToAction(nameof(Profile));
        }
        TempData["Notice"] = "Your fictional profile was deleted. Your account, other records, copies and backups were not deleted.";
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
