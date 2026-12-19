using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class NotificationsController(ApplicationDbContext db) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(long? beforeId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.UserNotifications.AsNoTracking().Where(x => x.RecipientUserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var items = await query.OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasOlder = items.Count > 200;
        if (hasOlder) items.RemoveAt(200);
        return View(new NotificationPage { Items = items, BeforeId = beforeId, NextBeforeId = hasOlder ? items[^1].Id : null });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> MarkRead(long id, long? beforeId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var changed = await db.UserNotifications.Where(x => x.Id == id && x.RecipientUserId == userId && !x.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true));
        if (changed == 0 && !await db.UserNotifications.AsNoTracking().AnyAsync(x => x.Id == id && x.RecipientUserId == userId)) return NotFound();
        return RedirectToAction(nameof(Index), new { beforeId });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(long id, bool confirm, long? beforeId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !confirm || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var deleted = await db.UserNotifications.Where(x => x.Id == id && x.RecipientUserId == userId).ExecuteDeleteAsync();
        if (deleted != 1) return NotFound();
        TempData["Notice"] = "The in-app notice was deleted. Backups are not affected.";
        return RedirectToAction(nameof(Index), new { beforeId });
    }
}
