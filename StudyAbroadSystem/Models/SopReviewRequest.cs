using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// Reviews are fictional-data-only. Access is granted by the draft owner and can be revoked.
public enum SopReviewStatus { Pending = 1, Accepted = 2, Declined = 3, Revoked = 4, Completed = 5 }
public class SopReviewRequest
{
    public int Id { get; set; }
    public int SopDraftId { get; set; }
    public SopDraft Draft { get; set; } = null!;
    [Required, MaxLength(450)] public string TutorUserId { get; set; } = "";
    public TutorProfile Tutor { get; set; } = null!;
    public SopReviewStatus Status { get; set; } = SopReviewStatus.Pending;
    [MaxLength(3000)] public string? Feedback { get; set; }
    public int? ReviewedRevision { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
