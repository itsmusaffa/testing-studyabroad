using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ExperiencesController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.AlumniExperiences.AsNoTracking()
            .Where(x => x.Author.IsDiscoverable && x.Author.User.EmailConfirmed &&
                db.UserRoles.Any(ur => ur.UserId == x.AuthorUserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)));
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var posts = await query.Include(x => x.Author).OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = posts.Count > 100;
        if (hasMore) posts.RemoveAt(100);
        return View(new ExperienceDirectoryPage { Posts = posts, BeforeId = beforeId, NextBeforeId = hasMore ? posts[^1].Id : null });
    }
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
        var now = DateTimeOffset.UtcNow;
        // The INSERT itself checks the current account and role, not only the cookie claim.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [AlumniExperiences]
            ([AuthorUserId], [Title], [Body], [CreatedAtUtc], [UpdatedAtUtc])
            SELECT p.[UserId], {input.Title}, {input.Body}, {now}, {now}
            FROM [AlumniProfiles] AS p INNER JOIN [AspNetUsers] AS u ON u.[Id] = p.[UserId]
            WHERE p.[UserId] = {id} AND u.[EmailConfirmed] = 1
              AND EXISTS (SELECT 1 FROM [AspNetUserRoles] AS ur INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                          WHERE ur.[UserId] = p.[UserId] AND r.[Name] = {AppRoles.Alumni})");
        if (inserted != 1) return Forbid();
        TempData["Notice"] = "Your experience was saved. It appears only while your alumni profile is discoverable.";
        return RedirectToAction(nameof(MyPosts));
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> MyPosts(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.AlumniExperiences.AsNoTracking().Where(x => x.AuthorUserId == id);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var posts = await query.OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = posts.Count > 100;
        if (hasMore) posts.RemoveAt(100);
        return View(new OwnExperiencePage { Posts = posts, BeforeId = beforeId, NextBeforeId = hasMore ? posts[^1].Id : null });
    }
    [HttpGet, Authorize(Roles = AppRoles.Alumni)] public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var post = await db.AlumniExperiences.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AuthorUserId == userId);
        if (post is null) return NotFound();
        return View("Form", new ExperienceInput { Id = post.Id, Title = post.Title, Body = post.Body, ExpectedUpdatedAtUtc = post.UpdatedAtUtc });
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Edit(ExperienceInput input)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.AuthorUserId == id)) return NotFound();
        Validate(input);
        if (!ValidVersion(input.ExpectedUpdatedAtUtc)) ModelState.AddModelError("", "The post version is invalid. Reopen the post before saving.");
        if (!ModelState.IsValid) return View("Form", input);
        var expected = input.ExpectedUpdatedAtUtc!.Value;
        var now = DateTimeOffset.UtcNow; if (now <= expected) now = expected.AddTicks(1);
        var changed = await db.AlumniExperiences.Where(x => x.Id == input.Id && x.AuthorUserId == id && x.UpdatedAtUtc == expected &&
            x.Author.User.EmailConfirmed && db.UserRoles.Any(ur => ur.UserId == x.AuthorUserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Title, input.Title).SetProperty(x => x.Body, input.Body).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1)
        {
            if (!await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.AuthorUserId == id)) return NotFound();
            if (!await db.AlumniProfiles.AsNoTracking().AnyAsync(x => x.UserId == id && x.User.EmailConfirmed &&
                db.UserRoles.Any(ur => ur.UserId == id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Alumni)))) return Forbid();
            ModelState.AddModelError("", "This post changed elsewhere. Copy any unsaved text, then reopen it before saving.");
            return View("Form", input);
        }
        TempData["Notice"] = "Your experience was updated."; return RedirectToAction(nameof(MyPosts));
    }
    [HttpPost, Authorize(Roles = AppRoles.Alumni), ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, DateTimeOffset? expectedUpdatedAtUtc, bool confirm)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || !ValidVersion(expectedUpdatedAtUtc) || !confirm) return BadRequest();
        var deleted = await db.AlumniExperiences.Where(x => x.Id == id && x.AuthorUserId == userId && x.UpdatedAtUtc == expectedUpdatedAtUtc!.Value).ExecuteDeleteAsync();
        if (deleted != 1)
        {
            if (!await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == id && x.AuthorUserId == userId)) return NotFound();
            TempData["Notice"] = "The post changed elsewhere. Review the latest version before deleting it.";
            return RedirectToAction(nameof(MyPosts));
        }
        TempData["Notice"] = "Your post was deleted. Backups and copies are not affected.";
        return RedirectToAction(nameof(MyPosts));
    }
    private static bool ValidVersion(DateTimeOffset? value) => value.HasValue && value.Value < DateTimeOffset.MaxValue;
    private void Validate(ExperienceInput input)
    {
        input.Title = input.Title?.Trim() ?? ""; input.Body = input.Body?.Trim() ?? "";
        if (input.Title.Length is 0 or > 150) ModelState.AddModelError(nameof(input.Title), "Enter a title of up to 150 characters.");
        if (input.Body.Length is 0 or > 3000) ModelState.AddModelError(nameof(input.Body), "Enter an experience of up to 3,000 characters.");
    }
}
