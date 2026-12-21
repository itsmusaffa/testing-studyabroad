using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

// Read-only sandbox investigation only. No result is proof of payment,
// and this controller cannot contact the provider, retry, settle or grant access.
[Authorize(Roles = AppRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SandboxReviewController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(long? beforeId = null)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actor is null || !User.IsInRole(AppRoles.Admin)) return Forbid();
        if (!ModelState.IsValid || (beforeId.HasValue && beforeId.Value < 1)) return BadRequest();
        // Recheck the actor's current confirmed account and Admin role in the
        // database, including within the row query after the first check.
        var eligible = db.Users.AsNoTracking().Where(u => u.Id == actor && u.EmailConfirmed &&
            db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Admin)));
        if (!await eligible.AnyAsync()) return Forbid();
        // An evidence record without a claim is an inconsistency to investigate,
        // not something to suppress or treat as a confirmed payment.
        var query = db.SandboxPaymentIntents.AsNoTracking().Where(i => eligible.Any() &&
            (i.DispatchClaimedAtUtc != null || db.SandboxValidationEvidence.Any(e => e.SandboxPaymentIntentId == i.Id)));
        if (beforeId.HasValue) query = query.Where(i => i.Id < beforeId.Value);
        var nowSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var rows = await query.OrderByDescending(i => i.Id).Take(101).Select(i => new SandboxReviewRow
        {
            IntentId = i.Id,
            BookingId = i.BookingRequestId,
            TransactionId = i.TransactionId,
            AmountPaisa = i.Snapshot.AmountPaisa,
            BookingStatus = i.Booking.Status,
            SnapshotDoesNotMatchBooking = i.BookingRequestId != i.Snapshot.BookingRequestId ||
                i.Booking.StudentUserId != i.Snapshot.StudentUserId ||
                i.Booking.TutorUserId != i.Snapshot.RateDecision.TutorUserId ||
                i.Booking.Status != BookingStatus.Accepted ||
                i.Booking.StartUnixSeconds != i.Snapshot.StartUnixSeconds ||
                i.Booking.DurationMinutes != i.Snapshot.DurationMinutes ||
                i.Booking.ConversationVersion != i.Snapshot.BookingVersion,
            // A later decision (including revocation or reapproval of the same
            // amount) requires review; comparing only the amount misses changes.
            RateDecisionChanged = i.Snapshot.RateDecision.TutorUserId != i.Booking.TutorUserId ||
                i.Snapshot.RateDecision.HourlyRateBdt != i.Snapshot.HourlyRateBdt ||
                db.TutorRateDecisions.Any(r => r.TutorUserId == i.Booking.TutorUserId && r.Id > i.Snapshot.TutorRateDecisionId),
            // This is a consistency warning, not evidence that a rate or payment is valid.
            SnapshotAmountMismatch = i.Snapshot.AmountPaisa !=
                ((long)i.Snapshot.HourlyRateBdt * 100L * i.Snapshot.DurationMinutes + 30L) / 60L,
            StudentCurrentlyIneligible = !db.Users.Any(u => u.Id == i.Booking.StudentUserId && u.EmailConfirmed &&
                db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Student))),
            TutorCurrentlyIneligible = !db.Users.Any(u => u.Id == i.Booking.TutorUserId && u.EmailConfirmed &&
                db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Tutor))),
            BookingStartPassed = i.Booking.StartUnixSeconds <= nowSeconds,
            ClaimedAtUtc = i.DispatchClaimedAtUtc,
            EvidenceRecorded = db.SandboxValidationEvidence.Any(e => e.SandboxPaymentIntentId == i.Id)
        }).ToListAsync();
        var hasMore = rows.Count > 100;
        if (hasMore) rows.RemoveAt(100);
        return View(new SandboxReviewPage { Rows = rows, NextBeforeId = hasMore ? rows[^1].IntentId : null });
    }
}
