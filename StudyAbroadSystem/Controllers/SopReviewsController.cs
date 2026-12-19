using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SopReviewsController(ApplicationDbContext db) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet, Authorize(Roles = AppRoles.Student)] public async Task<IActionResult> Share(int id, int? beforeId = null, string? tutorQuery = null, string? tutorAfter = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || id < 1 || (beforeId.HasValue && beforeId.Value < 1) ||
            tutorQuery?.Length > 100 || (tutorAfter is not null && (string.IsNullOrWhiteSpace(tutorAfter) || tutorAfter.Length > 450))) return BadRequest();
        tutorQuery = tutorQuery?.Trim();
        var draft = await db.SopDrafts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (draft is null) return NotFound();
        // Stable identity order, independent of editable display names. Eligibility is checked again on invite.
        var tutorQuerySet = db.TutorProfiles.AsNoTracking().Where(x => x.IsDiscoverable && x.UserId != userId && x.User.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == x.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor)));
        if (!string.IsNullOrWhiteSpace(tutorQuery)) tutorQuerySet = tutorQuerySet.Where(x => x.DisplayName.Contains(tutorQuery));
        if (tutorAfter is not null) tutorQuerySet = tutorQuerySet.Where(x => string.Compare(x.UserId, tutorAfter) > 0);
        var tutors = await tutorQuerySet.OrderBy(x => x.UserId).Take(101).ToListAsync();
        var hasMoreTutors = tutors.Count > 100;
        if (hasMoreTutors) tutors.RemoveAt(100);
        var query = db.SopReviewRequests.AsNoTracking().Where(x => x.SopDraftId == id && x.Draft.UserId == userId);
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var requests = await query.Include(x => x.Tutor).OrderByDescending(x => x.Id).Take(101).ToListAsync();
        var hasMore = requests.Count > 100;
        if (hasMore) requests.RemoveAt(100);
        return View(new SopReviewSharePage { Draft = draft, Tutors = tutors, Requests = requests,
            TutorQuery = tutorQuery, TutorAfter = tutorAfter, NextTutorAfter = hasMoreTutors ? tutors[^1].UserId : null,
            BeforeId = beforeId, NextBeforeId = hasMore ? requests[^1].Id : null });
    }

    [HttpPost, Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> Invite(int draftId, string? tutorUserId)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || draftId < 1 || string.IsNullOrWhiteSpace(tutorUserId) || tutorUserId.Length > 450 || tutorUserId == userId) return BadRequest();
        var now = DateTimeOffset.UtcNow;
        try
        {
            // Ownership and eligibility are checked by the insertion itself, rather than
            // read separately before an unguarded write or a concurrent draft deletion.
            var inserted = await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [SopReviewRequests]
                ([SopDraftId], [TutorUserId], [Status], [CreatedAtUtc], [UpdatedAtUtc])
                SELECT d.[Id], {tutorUserId}, {(int)SopReviewStatus.Pending}, {now}, {now}
                FROM [SopDrafts] AS d
                WHERE d.[Id] = {draftId} AND d.[UserId] = {userId}
                  AND EXISTS (SELECT 1 FROM [TutorProfiles] AS t
                    INNER JOIN [AspNetUsers] AS u ON u.[Id] = t.[UserId]
                    INNER JOIN [AspNetUserRoles] AS ur ON ur.[UserId] = u.[Id]
                    INNER JOIN [AspNetRoles] AS r ON r.[Id] = ur.[RoleId]
                    WHERE t.[UserId] = {tutorUserId} AND t.[IsDiscoverable] = 1 AND u.[EmailConfirmed] = 1 AND r.[Name] = {AppRoles.Tutor})");
            if (inserted != 1) return NotFound();
            TempData["Notice"] = "Review request sent in this application. No payment or email was sent.";
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067)
        {
            if (!await db.SopReviewRequests.AsNoTracking().AnyAsync(x => x.SopDraftId == draftId && x.Draft.UserId == userId && x.TutorUserId == tutorUserId && (x.Status == SopReviewStatus.Pending || x.Status == SopReviewStatus.Accepted))) throw;
            TempData["Notice"] = "A pending or accepted review request already exists.";
        }
        return RedirectToAction(nameof(Share), new { id = draftId });
    }

    [HttpPost, Authorize(Roles = AppRoles.Student), ValidateAntiForgeryToken] public async Task<IActionResult> Revoke(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var now = DateTimeOffset.UtcNow;
        var changed = await db.SopReviewRequests.Where(x => x.Id == id && x.Draft.UserId == userId &&
            (x.Status == SopReviewStatus.Pending || x.Status == SopReviewStatus.Accepted || x.Status == SopReviewStatus.Completed))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SopReviewStatus.Revoked).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        TempData["Notice"] = "Review access was revoked. Any feedback remains visible to you until the draft is deleted.";
        return RedirectToAction("Index", "Sop");
    }

    [HttpGet, Authorize(Roles = AppRoles.Tutor)] public async Task<IActionResult> Inbox(int? beforeId = null)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        var query = db.SopReviewRequests.AsNoTracking().Where(x => x.TutorUserId == userId &&
            (x.Status == SopReviewStatus.Pending || x.Status == SopReviewStatus.Accepted || x.Status == SopReviewStatus.Completed));
        if (beforeId.HasValue) query = query.Where(x => x.Id < beforeId.Value);
        var requests = await query.OrderByDescending(x => x.Id).Take(101)
            .Select(x => new SopReviewInboxItem { Id = x.Id, DraftTitle = x.Draft.Title, Status = x.Status }).ToListAsync();
        var hasMore = requests.Count > 100;
        if (hasMore) requests.RemoveAt(100);
        return View(new SopReviewInboxPage { Requests = requests, BeforeId = beforeId, NextBeforeId = hasMore ? requests[^1].Id : null });
    }
    [HttpPost, Authorize(Roles = AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> Respond(int id, SopReviewStatus decision)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        if (!ModelState.IsValid || (decision != SopReviewStatus.Accepted && decision != SopReviewStatus.Declined)) return BadRequest();
        var now = DateTimeOffset.UtcNow;
        var changed = await db.SopReviewRequests.Where(x => x.Id == id && x.TutorUserId == userId && x.Status == SopReviewStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, decision).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed != 1) return NotFound();
        TempData["Notice"] = "Review request updated. No payment was taken.";
        return RedirectToAction(nameof(Inbox));
    }
    private async Task<SopReviewRequest?> AcceptedFor(int id, string userId) => await db.SopReviewRequests.AsNoTracking()
        .Where(x => x.Id == id && x.TutorUserId == userId && x.Status == SopReviewStatus.Accepted)
        .Include(x => x.Draft).SingleOrDefaultAsync();

    [HttpGet, Authorize(Roles = AppRoles.Tutor)] public async Task<IActionResult> Review(int id)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var request = await AcceptedFor(id, userId); if (request is null) return NotFound();
        return View(new SopReviewFeedbackPage { Request = request, Input = new SopReviewFeedbackInput { Id = id, ExpectedRevision = request.Draft.Revision } });
    }
    [HttpPost, Authorize(Roles = AppRoles.Tutor), ValidateAntiForgeryToken] public async Task<IActionResult> SubmitFeedback(SopReviewFeedbackInput input)
    {
        var userId = CurrentUserId; if (userId is null) return Forbid();
        var request = await AcceptedFor(input.Id, userId); if (request is null) return NotFound();
        input.Feedback = input.Feedback?.Trim() ?? "";
        if (input.Feedback.Length is 0 or > 3000) ModelState.AddModelError(nameof(input.Feedback), "Enter feedback of up to 3,000 characters.");
        if (input.ExpectedRevision < 1) ModelState.AddModelError("", "The draft revision is invalid.");
        if (!ModelState.IsValid) return View("Review", new SopReviewFeedbackPage { Request = request, Input = input });
        var now = DateTimeOffset.UtcNow;
        // The write itself rechecks reviewer, active consent and draft revision.
        var changed = await db.SopReviewRequests.Where(x => x.Id == input.Id && x.TutorUserId == userId && x.Status == SopReviewStatus.Accepted && x.Draft.Revision == input.ExpectedRevision)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Feedback, input.Feedback).SetProperty(x => x.ReviewedRevision, input.ExpectedRevision)
                .SetProperty(x => x.Status, SopReviewStatus.Completed).SetProperty(x => x.UpdatedAtUtc, now));
        if (changed == 0)
        {
            request = await AcceptedFor(input.Id, userId);
            if (request is null) return NotFound();
            ModelState.AddModelError("", "The draft changed. Copy your feedback, then reopen the current draft before submitting.");
            return View("Review", new SopReviewFeedbackPage { Request = request, Input = input });
        }
        TempData["Notice"] = "Feedback saved for the student. No payment or email was sent.";
        return RedirectToAction(nameof(Inbox));
    }
}
