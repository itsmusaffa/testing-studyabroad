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
public class PracticeController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<PracticePage> PageFor(string userId, PracticeInput? input = null, int? beforeId = null)
    {
        var query = db.PracticeAttempts.AsNoTracking().Where(x => x.UserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var attempts = await query.OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasMore = attempts.Count > 200;
        if (hasMore) attempts.RemoveAt(200);
        return new PracticePage { Input = input ?? new PracticeInput(), Attempts = attempts, BeforeId = beforeId,
            NextBeforeId = hasMore ? attempts[^1].Id : null };
    }

    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        return View(await PageFor(userId, beforeId: beforeId));
    }

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(PracticeInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        input.Label = input.Label?.Trim() ?? "";
        if (input.Label.Length is 0 or > 100) ModelState.AddModelError(nameof(input.Label), "Enter a label of up to 100 characters.");
        if (!input.Percentage.HasValue || input.Percentage < 0 || input.Percentage > 100) ModelState.AddModelError(nameof(input.Percentage), "Enter a whole-number percentage from 0 to 100.");
        if (!ModelState.IsValid) return View("Index", await PageFor(userId, input));
        db.PracticeAttempts.Add(new PracticeAttempt { UserId = userId, Label = input.Label, Percentage = input.Percentage!.Value });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Your personal practice record was saved; it is not an official result.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var attempt = await db.PracticeAttempts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        return attempt is null ? NotFound() : View(new PracticeEditInput { Id = attempt.Id, Label = attempt.Label, Percentage = attempt.Percentage, ExpectedRevision = attempt.Revision });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Edit(PracticeEditInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
        input.Label = input.Label?.Trim() ?? "";
        if (input.Label.Length is 0 or > 100) ModelState.AddModelError(nameof(input.Label), "Enter a label of up to 100 characters.");
        if (!input.Percentage.HasValue || input.Percentage < 0 || input.Percentage > 100) ModelState.AddModelError(nameof(input.Percentage), "Enter a whole-number percentage from 0 to 100.");
        if (input.ExpectedRevision < 1 || input.ExpectedRevision == int.MaxValue)
            ModelState.AddModelError("", "The record revision is invalid. Reopen the record before saving.");
        if (!ModelState.IsValid) return View(input);
        var changed = await db.PracticeAttempts.Where(x => x.Id == input.Id && x.UserId == userId && x.Revision == input.ExpectedRevision)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Label, input.Label).SetProperty(x => x.Percentage, input.Percentage!.Value).SetProperty(x => x.Revision, x => x.Revision + 1));
        if (changed == 0)
        {
            if (!await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
            ModelState.AddModelError("", "This record changed elsewhere. Copy your changes and reopen the record before saving.");
            return View(input);
        }
        TempData["Notice"] = "Your personal practice record was updated; it is not an official result.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, int expectedRevision, bool confirm)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || expectedRevision < 1 || !confirm) return BadRequest();
        var deleted = await db.PracticeAttempts.Where(x => x.Id == id && x.UserId == userId && x.Revision == expectedRevision).ExecuteDeleteAsync();
        if (deleted == 0)
        {
            if (!await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
            TempData["Notice"] = "The record changed elsewhere and was not deleted. Review it before trying again.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Notice"] = "The personal practice record was deleted. Backups are not removed.";
        return RedirectToAction(nameof(Index));
    }
}
