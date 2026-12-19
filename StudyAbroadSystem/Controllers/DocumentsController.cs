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
public class DocumentsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private async Task<DocumentPage> PageFor(string userId, DocumentInput? input = null, int? beforeId = null)
    {
        var query = db.DocumentRecords.AsNoTracking().Where(x => x.UserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var records = await query.OrderByDescending(x => x.Id).Take(201).ToListAsync();
        var hasMore = records.Count > 200;
        if (hasMore) records.RemoveAt(200);
        return new DocumentPage { Input = input ?? new DocumentInput { Status = DocumentRecordStatus.ToPrepare },
            Records = records, BeforeId = beforeId, NextBeforeId = hasMore ? records[^1].Id : null };
    }
    [HttpGet] public async Task<IActionResult> Index(int? beforeId = null)
    {
        var id = CurrentUserId; if (id is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        return View(await PageFor(id, beforeId: beforeId));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(DocumentInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        Validate(input);
        if (!ModelState.IsValid) return View("Index", await PageFor(userId, input));
        db.DocumentRecords.Add(new DocumentRecord { UserId = userId, Label = input.Label, Kind = input.Kind, ExpiryDate = input.ExpiryDate, Status = input.Status!.Value });
        await db.SaveChangesAsync(); TempData["Notice"] = "Your metadata record was saved. No file was uploaded."; return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Update(DocumentInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        Validate(input);
        if (input.Id < 1 || input.ExpectedRevision < 1 || input.ExpectedRevision == int.MaxValue) ModelState.AddModelError("", "The record version is invalid.");
        if (!ModelState.IsValid) { TempData["Notice"] = "The record was not saved. Check the fields and try again."; return RedirectToAction(nameof(Index)); }
        var now = DateTimeOffset.UtcNow;
        var changed = await db.DocumentRecords.Where(x => x.Id == input.Id && x.UserId == userId && x.Revision == input.ExpectedRevision)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Label, input.Label).SetProperty(x => x.Kind, input.Kind)
                .SetProperty(x => x.ExpiryDate, input.ExpiryDate).SetProperty(x => x.Status, input.Status!.Value)
                .SetProperty(x => x.Revision, x => x.Revision + 1).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed == 0)
        {
            if (!await db.DocumentRecords.AnyAsync(x => x.Id == input.Id && x.UserId == userId)) return NotFound();
            TempData["Notice"] = "This record changed elsewhere. Review the latest version before trying again."; return RedirectToAction(nameof(Index));
        }
        TempData["Notice"] = "Your metadata record was updated."; return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id, int expectedRevision, bool confirm)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || expectedRevision < 1 || !confirm) return BadRequest();
        var deleted = await db.DocumentRecords.Where(x => x.Id == id && x.UserId == userId && x.Revision == expectedRevision)
            .ExecuteDeleteAsync();
        if (deleted == 0)
        {
            if (!await db.DocumentRecords.AsNoTracking().AnyAsync(x => x.Id == id && x.UserId == userId)) return NotFound();
            TempData["Notice"] = "This record changed elsewhere. Review the latest version before deleting it.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Notice"] = "Your metadata record was deleted. Backups are not affected.";
        return RedirectToAction(nameof(Index));
    }
    private void Validate(DocumentInput input)
    {
        input.Label = input.Label?.Trim() ?? ""; input.Kind = input.Kind?.Trim() ?? "";
        if (input.Label.Length is 0 or > 100) ModelState.AddModelError(nameof(input.Label), "Enter a label of up to 100 characters.");
        if (input.Kind.Length is 0 or > 80) ModelState.AddModelError(nameof(input.Kind), "Enter a category of up to 80 characters.");
        if (!input.Status.HasValue || !Enum.IsDefined(input.Status.Value)) ModelState.AddModelError(nameof(input.Status), "Choose a valid status.");
    }
}
