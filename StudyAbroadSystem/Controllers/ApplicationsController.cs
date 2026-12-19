using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ApplicationsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<ApplicationPage> PageFor(string userId, ApplicationInput? input = null, int? beforeId = null)
    {
        var query = db.ApplicationRecords.AsNoTracking().Where(x => x.UserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var entries = await query.Include(x => x.University).ThenInclude(x => x.Country).OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasMore = entries.Count > 200;
        if (hasMore) entries.RemoveAt(200);
        return new ApplicationPage { Input = input ?? new ApplicationInput(), Entries = entries, BeforeId = beforeId,
            NextBeforeId = hasMore ? entries[^1].Id : null,
            Universities = await db.Universities.AsNoTracking().Include(x => x.Country).OrderBy(x => x.Name).Take(200).ToListAsync() };
    }
    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        return View(await PageFor(id, beforeId: beforeId));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(ApplicationInput input)
    {
        var id = CurrentUserId;
        if (id is null) return Forbid();
        input.ProgrammeDescription = input.ProgrammeDescription?.Trim() ?? "";
        if (input.ProgrammeDescription.Length is 0 or > 150) ModelState.AddModelError(nameof(input.ProgrammeDescription), "Enter a programme description of up to 150 characters.");
        if (input.UniversityId < 1 || !await db.Universities.AnyAsync(x => x.Id == input.UniversityId)) ModelState.AddModelError(nameof(input.UniversityId), "Select an available institution.");
        if (!ModelState.IsValid) return View("Index", await PageFor(id, input));
        db.ApplicationRecords.Add(new ApplicationRecord { UserId = id, UniversityId = input.UniversityId, ProgrammeDescription = input.ProgrammeDescription });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Your personal application record was added; nothing was submitted externally.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SetStatus(int id, ReportedApplicationStatus expectedStatus, ReportedApplicationStatus status, DateTimeOffset? expectedUpdatedAtUtc)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !Enum.IsDefined(expectedStatus) || !Enum.IsDefined(status) || !ValidVersion(expectedUpdatedAtUtc)) return BadRequest();
        var updatedAt = NextVersion(expectedUpdatedAtUtc!.Value);
        var updated = await db.ApplicationRecords.Where(x => x.Id == id && x.UserId == userId && x.Status == expectedStatus && x.UpdatedAtUtc == expectedUpdatedAtUtc.Value)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.UpdatedAtUtc, updatedAt));
        if (updated == 0)
        {
            if (!await db.ApplicationRecords.AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
            TempData["Notice"] = "This record changed elsewhere. Review its current status and try again.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Notice"] = "Your personal status was updated; no institution was contacted.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> UpdateDescription(int id, string? programmeDescription, DateTimeOffset? expectedUpdatedAtUtc)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        programmeDescription = programmeDescription?.Trim() ?? "";
        if (!ModelState.IsValid || id < 1 || !ValidVersion(expectedUpdatedAtUtc) || programmeDescription.Length is 0 or > 150) return BadRequest();
        var next = NextVersion(expectedUpdatedAtUtc!.Value);
        var changed = await db.ApplicationRecords.Where(x => x.Id == id && x.UserId == userId && x.UpdatedAtUtc == expectedUpdatedAtUtc.Value)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ProgrammeDescription, programmeDescription).SetProperty(x => x.UpdatedAtUtc, next));
        if (changed != 1) return await MissingOrStale(id, userId);
        TempData["Notice"] = "Your personal description was updated; no institution was contacted.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, DateTimeOffset? expectedUpdatedAtUtc, bool confirm)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !ValidVersion(expectedUpdatedAtUtc) || !confirm) return BadRequest();
        var deleted = await db.ApplicationRecords.Where(x => x.Id == id && x.UserId == userId && x.UpdatedAtUtc == expectedUpdatedAtUtc!.Value).ExecuteDeleteAsync();
        if (deleted != 1) return await MissingOrStale(id, userId);
        TempData["Notice"] = "Your personal record was deleted. Backups are not affected; no institution was contacted.";
        return RedirectToAction(nameof(Index));
    }
    private async Task<IActionResult> MissingOrStale(int id, string userId)
    {
        if (!await db.ApplicationRecords.AsNoTracking().AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
        TempData["Notice"] = "This record changed elsewhere. Review the latest version before trying again.";
        return RedirectToAction(nameof(Index));
    }
    private static bool ValidVersion(DateTimeOffset? value) => value.HasValue && value.Value < DateTimeOffset.MaxValue;
    private static DateTimeOffset NextVersion(DateTimeOffset expected)
    {
        var now = DateTimeOffset.UtcNow;
        return now > expected ? now : expected.AddTicks(1);
    }
}
