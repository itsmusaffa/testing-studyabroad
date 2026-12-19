using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class DashboardController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Forbid();
        return View(new DashboardPage
        {
            ShortlistedInstitutions = await db.UniversityShortlistEntries.CountAsync(x => x.UserId == userId),
            Applications = await db.ApplicationRecords.CountAsync(x => x.UserId == userId),
            Documents = await db.DocumentRecords.CountAsync(x => x.UserId == userId),
            OpenPlanningItems = await db.PlanningEntries.CountAsync(x => x.UserId == userId && x.Status != PlanningStatus.Complete),
            UnreadNotifications = await db.UserNotifications.CountAsync(x => x.RecipientUserId == userId && !x.IsRead)
        });
    }
}
