using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class PracticeController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<PracticePage> PageFor(string userId, PracticeInput? input = null) => new()
    {
        Input = input ?? new PracticeInput(),
        Attempts = await db.PracticeAttempts.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Id).Take(200).ToListAsync()
    };

    [HttpGet] public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;
        return userId is null ? Forbid() : View(await PageFor(userId));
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
}
