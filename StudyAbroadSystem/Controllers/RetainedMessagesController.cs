using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

// Any signed-in former participant can manage only their own sent messages after disconnect.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RetainedMessagesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.ConnectionMessages.AsNoTracking().Where(x => x.SenderUserId == userId && x.Connection.Status == ConnectStatus.Cancelled &&
            (x.Connection.StudentUserId == userId || x.Connection.AlumniUserId == userId));
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var messages = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = messages.Count > 100;
        if (hasMore) messages.RemoveAt(100);
        return View(new RetainedMessagePage { Messages = messages, BeforeId = beforeId, NextBeforeId = hasMore ? messages[^1].Id : null });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(long id, bool confirm, long? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !confirm || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var deleted = await db.ConnectionMessages.Where(x => x.Id == id && x.SenderUserId == userId && x.Connection.Status == ConnectStatus.Cancelled &&
            (x.Connection.StudentUserId == userId || x.Connection.AlumniUserId == userId)).ExecuteDeleteAsync();
        if (deleted != 1) return NotFound();
        TempData["Notice"] = "Your message was removed from this application. Copies, notifications and backups are not removed.";
        return RedirectToAction(nameof(Index), new { beforeId });
    }
}
