using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SopController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.SopDrafts.AsNoTracking().Where(x => x.UserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        // The list needs only metadata; draft body is retrieved by owner-scoped edit/download.
        var drafts = await query.OrderByDescending(x => x.Id).Take(101)
            .Select(x => new SopDraftSummary { Id = x.Id, Title = x.Title, Revision = x.Revision }).ToListAsync();
        var hasMore = drafts.Count > 100;
        if (hasMore) drafts.RemoveAt(100);
        return View(new SopDraftPage { Drafts = drafts, BeforeId = beforeId, NextBeforeId = hasMore ? drafts[^1].Id : null });
    }
    [HttpGet] public IActionResult Create() => View("Form", new SopDraftInput());

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(SopDraftInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        // Ignore any client-provided ID or revision when creating a new record.
        input.Id = 0; input.ExpectedRevision = 0;
        Validate(input);
        if (!ModelState.IsValid) return View("Form", input);
        db.SopDrafts.Add(new SopDraft { UserId = userId, Title = input.Title, Body = input.Body ?? "" });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Your fictional draft was saved. Nothing was submitted or reviewed.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var draft = await db.SopDrafts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        return draft is null ? NotFound() : View("Form", new SopDraftInput { Id = draft.Id, ExpectedRevision = draft.Revision, Title = draft.Title, Body = draft.Body });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Edit(SopDraftInput input)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!await db.SopDrafts.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
        Validate(input);
        if (input.ExpectedRevision < 1 || input.ExpectedRevision == int.MaxValue) ModelState.AddModelError("", "The draft revision is invalid. Reopen the draft before saving.");
        if (!ModelState.IsValid) return View("Form", input);
        var now = DateTimeOffset.UtcNow;
        var changed = await db.SopDrafts.Where(x => x.Id == input.Id && x.UserId == userId && x.Revision == input.ExpectedRevision)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Title, input.Title).SetProperty(x => x.Body, input.Body ?? "")
                .SetProperty(x => x.Revision, x => x.Revision + 1).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed == 0)
        {
            if (!await db.SopDrafts.AsNoTracking().AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
            ModelState.AddModelError("", "This draft changed elsewhere. Copy your unsaved text, then reopen the draft before saving.");
            return View("Form", input);
        }
        TempData["Notice"] = "Your fictional draft was updated. Nothing was submitted or reviewed.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet] public async Task<IActionResult> Download(int id)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        var draft = await db.SopDrafts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (draft is null) return NotFound();
        // A fixed filename avoids placing user-controlled text in a response header.
        return File(Encoding.UTF8.GetBytes(draft.Title + "\n\n" + draft.Body), "text/plain; charset=utf-8", "fictional-sop-draft.txt");
    }

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, int expectedRevision, bool confirm)
    {
        var userId = CurrentUserId;
        if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || expectedRevision < 1 || !confirm) return BadRequest();
        var deleted = await db.SopDrafts.Where(x => x.Id == id && x.UserId == userId && x.Revision == expectedRevision).ExecuteDeleteAsync();
        if (deleted == 0)
        {
            if (!await db.SopDrafts.AsNoTracking().AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
            TempData["Notice"] = "The draft changed elsewhere and was not deleted. Review it before trying again.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Notice"] = "The fictional draft and its in-app review history were deleted. Existing downloads, copies and backups are not removed.";
        return RedirectToAction(nameof(Index));
    }

    private void Validate(SopDraftInput input)
    {
        input.Title = input.Title?.Trim() ?? "";
        input.Body ??= "";
        if (input.Title.Length is 0 or > 150) ModelState.AddModelError(nameof(input.Title), "Enter a title of up to 150 characters.");
        if (input.Body.Length > 10000) ModelState.AddModelError(nameof(input.Body), "Draft text must be at most 10,000 characters.");
    }
}
