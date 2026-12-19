using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

// Former alumni may delete only their own posts while they can still sign in.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RetainedExperiencesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.AlumniExperiences.AsNoTracking().Where(x => x.AuthorUserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var posts = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = posts.Count > 100;
        if (hasMore) posts.RemoveAt(100);
        return View(new RetainedExperiencePage { Posts = posts, BeforeId = beforeId, NextBeforeId = hasMore ? posts[^1].Id : null });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, DateTimeOffset? expectedUpdatedAtUtc, bool confirm, int? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !expectedUpdatedAtUtc.HasValue || expectedUpdatedAtUtc.Value == DateTimeOffset.MaxValue || !confirm || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var deleted = await db.AlumniExperiences.Where(x => x.Id == id && x.AuthorUserId == userId && x.UpdatedAtUtc == expectedUpdatedAtUtc.Value).ExecuteDeleteAsync();
        if (deleted != 1)
        {
            if (!await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == id && x.AuthorUserId == userId)) return NotFound();
            TempData["Notice"] = "This post changed elsewhere. Review the latest version before deleting it.";
            return RedirectToAction(nameof(Index), new { beforeId });
        }
        TempData["Notice"] = "Your post was deleted. Copies and backups are not affected.";
        return RedirectToAction(nameof(Index), new { beforeId });
    }
}
