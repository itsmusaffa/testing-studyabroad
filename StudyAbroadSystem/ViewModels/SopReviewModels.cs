using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;

public class SopReviewSharePage
{
    public SopDraft Draft { get; init; } = null!;
    public IReadOnlyList<TutorProfile> Tutors { get; init; } = Array.Empty<TutorProfile>();
    public string? TutorQuery { get; init; }
    public string? TutorAfter { get; init; }
    public string? NextTutorAfter { get; init; }
    public IReadOnlyList<SopReviewRequest> Requests { get; init; } = Array.Empty<SopReviewRequest>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class SopReviewInboxPage
{
    public IReadOnlyList<SopReviewInboxItem> Requests { get; init; } = Array.Empty<SopReviewInboxItem>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class SopReviewInboxItem
{
    public int Id { get; init; }
    public string DraftTitle { get; init; } = "";
    public SopReviewStatus Status { get; init; }
}
public class SopReviewFeedbackInput
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Range(1, int.MaxValue)] public int ExpectedRevision { get; set; }
    [Required, StringLength(3000)] public string Feedback { get; set; } = "";
}
public class SopReviewFeedbackPage
{
    public SopReviewRequest Request { get; init; } = null!;
    public SopReviewFeedbackInput Input { get; init; } = new();
}
