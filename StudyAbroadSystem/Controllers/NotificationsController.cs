using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
namespace StudyAbroadSystem.Controllers;

[Authorize]
public class NotificationsController(ApplicationDbContext db) : Controller
{
    [HttpGet] public async Task<IActionResult> Index()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier); if (id is null) return Forbid();
        return View(await db.UserNotifications.AsNoTracking().Where(x => x.RecipientUserId == id).OrderByDescending(x => x.Id).Take(200).ToListAsync());
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> MarkRead(long id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); if (userId is null) return Forbid();
        var changed = await db.UserNotifications.Where(x => x.Id == id && x.RecipientUserId == userId && !x.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true));
        if (changed == 0 && !await db.UserNotifications.AnyAsync(x => x.Id == id && x.RecipientUserId == userId)) return NotFound();
        return RedirectToAction(nameof(Index));
    }
}
