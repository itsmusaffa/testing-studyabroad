using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

// Student access is enforced by the server; personal records are owner scoped.
[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PlanningController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<PlanningPage> PageFor(string userId, PlanningInput? input = null, PlanningCategory? filter = null, int? beforeId = null)
    {
        var query = db.PlanningEntries.AsNoTracking().Where(x => x.UserId == userId && (!filter.HasValue || x.Category == filter.Value));
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var entries = await query.OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasMore = entries.Count > 200;
        if (hasMore) entries.RemoveAt(200);
        return new PlanningPage { Input = input ?? new PlanningInput { Category = filter }, Filter = filter, Entries = entries,
            BeforeId = beforeId, NextBeforeId = hasMore ? entries[^1].Id : null };
    }

    [HttpGet] public async Task<IActionResult> Index(PlanningCategory? category = null, int? beforeId = null)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || (category.HasValue && !Enum.IsDefined(category.Value)) || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        return View(await PageFor(userId, filter: category, beforeId: beforeId));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlanningInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        input.Title = input.Title?.Trim() ?? "";
        input.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        if (input.Title.Length is 0 or > 150) ModelState.AddModelError(nameof(input.Title), "Enter a title of up to 150 characters.");
        if (input.Notes?.Length > 1000) ModelState.AddModelError(nameof(input.Notes), "Notes must be no more than 1,000 characters.");
        if (!input.Category.HasValue || !Enum.IsDefined(input.Category.Value)) ModelState.AddModelError(nameof(input.Category), "Choose a valid category.");
        if (!ModelState.IsValid) return View("Index", await PageFor(userId, input));
        db.PlanningEntries.Add(new PlanningEntry { UserId = userId, Title = input.Title, Notes = input.Notes, Category = input.Category!.Value });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Your planning item was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStarterChecklist(PlanningCategory category)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid) return BadRequest();
        string[]? titles = category switch
        {
            PlanningCategory.Application => ["Check the institution's current application process", "Record a personal reminder for application dates", "Review your application directly with the institution"],
            PlanningCategory.Document => ["Check which documents the institution requests", "Plan how to obtain documents from their issuer", "Check document submission instructions directly"],
            PlanningCategory.Eligibility => ["Check the institution's published entry criteria", "Confirm current requirements with the institution", "List questions for the relevant admissions office"],
            PlanningCategory.TestPreparation => ["Check accepted tests with the institution", "Plan practice sessions", "Check registration instructions with the test provider"],
            PlanningCategory.SopReview => ["Check the institution's statement instructions", "Plan a personal outline outside this application", "Arrange independent feedback and revise"],
            _ => null
        };
        if (titles is null) return BadRequest();
        db.PlanningEntries.AddRange(titles.Select(title => new PlanningEntry { UserId = userId, Category = category, Title = title }));
        await db.SaveChangesAsync();
        TempData["Notice"] = "Three personal reminders were added. Check requirements independently; these are not a service or official checklist.";
        return RedirectToAction(nameof(Index), new { category });
    }

    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var entry = await db.PlanningEntries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (entry is null) return NotFound();
        return View(new PlanningEditInput { Id = entry.Id, Title = entry.Title, Notes = entry.Notes, Category = entry.Category, ExpectedUpdatedAtUtc = entry.UpdatedAtUtc });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PlanningEditInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!await db.PlanningEntries.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
        input.Title = input.Title?.Trim() ?? "";
        input.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        if (input.Title.Length is 0 or > 150) ModelState.AddModelError(nameof(input.Title), "Enter a title of up to 150 characters.");
        if (input.Notes?.Length > 1000) ModelState.AddModelError(nameof(input.Notes), "Notes must be no more than 1,000 characters.");
        if (!input.Category.HasValue || !Enum.IsDefined(input.Category.Value)) ModelState.AddModelError(nameof(input.Category), "Choose a valid category.");
        if (!ValidVersion(input.ExpectedUpdatedAtUtc)) ModelState.AddModelError("", "The record version is invalid. Reload the reminder before saving.");
        if (!ModelState.IsValid) return View(input);
        var expected = input.ExpectedUpdatedAtUtc!.Value;
        var now = DateTimeOffset.UtcNow;
        if (now <= expected && expected < DateTimeOffset.MaxValue) now = expected.AddTicks(1);
        var changed = await db.PlanningEntries.Where(x => x.Id == input.Id && x.UserId == userId && x.UpdatedAtUtc == expected)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Title, input.Title).SetProperty(x => x.Notes, input.Notes)
                .SetProperty(x => x.Category, input.Category!.Value).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed == 0)
        {
            if (!await db.PlanningEntries.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
            ModelState.AddModelError("", "This reminder changed elsewhere. Copy any unsaved changes, return to the planning board and reopen it before saving.");
            return View(input);
        }
        TempData["Notice"] = "Your planning item was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, PlanningStatus status, DateTimeOffset? expectedUpdatedAtUtc)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !Enum.IsDefined(status) || !ValidVersion(expectedUpdatedAtUtc)) return BadRequest();
        var expected = expectedUpdatedAtUtc!.Value;
        var now = DateTimeOffset.UtcNow;
        if (now <= expected) now = expected.AddTicks(1);
        var changed = await db.PlanningEntries.Where(x => x.Id == id && x.UserId == userId && x.UpdatedAtUtc == expected)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return await MissingOrStale(id, userId);
        TempData["Notice"] = "Your planning status was updated.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, DateTimeOffset? expectedUpdatedAtUtc, bool confirm)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !ValidVersion(expectedUpdatedAtUtc) || !confirm) return BadRequest();
        var deleted = await db.PlanningEntries.Where(x => x.Id == id && x.UserId == userId && x.UpdatedAtUtc == expectedUpdatedAtUtc!.Value).ExecuteDeleteAsync();
        if (deleted != 1) return await MissingOrStale(id, userId);
        TempData["Notice"] = "The reminder was deleted. Backups are not affected.";
        return RedirectToAction(nameof(Index));
    }
    private async Task<IActionResult> MissingOrStale(int id, string userId)
    {
        if (!await db.PlanningEntries.AsNoTracking().AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
        TempData["Notice"] = "This reminder changed elsewhere. Review the latest version before trying again.";
        return RedirectToAction(nameof(Index));
    }
    private static bool ValidVersion(DateTimeOffset? value) => value.HasValue && value.Value < DateTimeOffset.MaxValue;
}
