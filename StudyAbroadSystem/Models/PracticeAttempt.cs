using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.Models;

// Self-reported practice only; this is not an official test result.
public class PracticeAttempt
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(100)] public string Label { get; set; } = "";
    public int Percentage { get; set; }
    public int Revision { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
