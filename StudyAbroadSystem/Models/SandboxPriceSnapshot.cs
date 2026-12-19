using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// An inert fictional price snapshot. It is not a payment, checkout or reservation.
public class SandboxPriceSnapshot
{
    public long Id { get; set; }
    [Required, MaxLength(32)] public string SnapshotKey { get; set; } = "";
    public int BookingRequestId { get; set; }
    // Version observed at capture, invalidated by an in-app reschedule.
    public int BookingVersion { get; set; }
    public BookingRequest Booking { get; set; } = null!;
    [Required, MaxLength(450)] public string StudentUserId { get; set; } = "";
    public long TutorRateDecisionId { get; set; }
    public TutorRateDecision RateDecision { get; set; } = null!;
    public long StartUnixSeconds { get; set; }
    public int DurationMinutes { get; set; }
    public int HourlyRateBdt { get; set; }
    public long AmountPaisa { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
