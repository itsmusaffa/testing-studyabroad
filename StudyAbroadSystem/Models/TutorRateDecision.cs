using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// Append-only administrative decisions for fictional sandbox planning; not payment records.
public class TutorRateDecision
{
    public long Id { get; set; }
    [Required, MaxLength(450)] public string TutorUserId { get; set; } = "";
    public TutorProfile Tutor { get; set; } = null!;
    [Required, MaxLength(450)] public string ActorUserId { get; set; } = "";
    // Null revokes the previous approval; there is no implicit or seeded price.
    public int? HourlyRateBdt { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
