using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.Models;

// Fictional, student-authored draft only: never submitted or reviewed by this application.
public class SopDraft
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(10000)] public string Body { get; set; } = "";
    public int Revision { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
