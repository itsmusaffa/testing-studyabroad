using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
public class ExperiencesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index() => View(await db.AlumniExperiences.AsNoTracking()
        .Where(x => x.Author.IsDiscoverable).Include(x => x.Author).OrderByDescending(x => x.Id).Take(100).ToListAsync());
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Create()
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!await db.AlumniProfiles.AnyAsync(x => x.UserId == id)) { TempData["Notice"] = "Create an alumni profile first."; return RedirectToAction("Profile", "Alumni"); }
        return View("Form", new ExperienceInput());
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Create(ExperienceInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        input.Id = 0;
        Validate(input);
        if (!ModelState.IsValid) return View("Form", input);
        if (!await db.AlumniProfiles.AnyAsync(x => x.UserId == id)) return Forbid();
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = id, Title = input.Title, Body = input.Body });
        await db.SaveChangesAsync(); TempData["Notice"] = "Your experience was saved. It appears only while your alumni profile is discoverable.";
        return RedirectToAction(nameof(MyPosts));
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> MyPosts()
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        return View(await db.AlumniExperiences.AsNoTracking().Where(x => x.AuthorUserId == id).OrderByDescending(x => x.Id).Take(100).ToListAsync());
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var post = await db.AlumniExperiences.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AuthorUserId == userId);
        if (post is null) return NotFound();
        return View("Form", new ExperienceInput { Id = post.Id, Title = post.Title, Body = post.Body });
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Edit(ExperienceInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        var post = await db.AlumniExperiences.SingleOrDefaultAsync(x => x.Id == input.Id && x.AuthorUserId == id);
        if (post is null) return NotFound();
        Validate(input);
        if (!ModelState.IsValid) return View("Form", input);
        post.Title = input.Title; post.Body = input.Body; post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(); TempData["Notice"] = "Your experience was updated."; return RedirectToAction(nameof(MyPosts));
    }
    private void Validate(ExperienceInput input)
    {
        input.Title = input.Title?.Trim() ?? ""; input.Body = input.Body?.Trim() ?? "";
        if (input.Title.Length is 0 or > 150) ModelState.AddModelError(nameof(input.Title), "Enter a title of up to 150 characters.");
        if (input.Body.Length is 0 or > 3000) ModelState.AddModelError(nameof(input.Body), "Enter an experience of up to 3,000 characters.");
    }
}
