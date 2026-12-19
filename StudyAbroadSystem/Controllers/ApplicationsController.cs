using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class ApplicationsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<ApplicationPage> PageFor(string userId, ApplicationInput? input = null) => new()
    {
        Input = input ?? new ApplicationInput(),
        Entries = await db.ApplicationRecords.AsNoTracking().Where(x => x.UserId == userId)
            .Include(x => x.University).ThenInclude(x => x.Country).OrderByDescending(x => x.Id).Take(200).ToListAsync(),
        Universities = await db.Universities.AsNoTracking().Include(x => x.Country).OrderBy(x => x.Name).Take(200).ToListAsync()
    };
    [HttpGet] public async Task<IActionResult> Index()
    {
        var id = CurrentUserId;
        return id is null ? Forbid() : View(await PageFor(id));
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
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SetStatus(int id, ReportedApplicationStatus expectedStatus, ReportedApplicationStatus status)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || !Enum.IsDefined(expectedStatus) || !Enum.IsDefined(status)) return BadRequest();
        // The status is a user-reported note, not an external application action. Comparing the
        // previous value avoids silently overwriting another update from a different browser tab.
        var updatedAt = DateTimeOffset.UtcNow;
        var updated = await db.ApplicationRecords.Where(x => x.Id == id && x.UserId == userId && x.Status == expectedStatus)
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
}
