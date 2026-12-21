using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// Inert fictional intent only: no provider request, paid flag, reservation or entitlement.
public class SandboxPaymentIntent
{
    public long Id { get; set; }
    public int BookingRequestId { get; set; }
    public BookingRequest Booking { get; set; } = null!;
    public long SandboxPriceSnapshotId { get; set; }
    public SandboxPriceSnapshot Snapshot { get; set; } = null!;
    [Required, MaxLength(30)] public string TransactionId { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    // A claim is an uncertain dispatch attempt, never a provider session or payment.
    public DateTimeOffset? DispatchClaimedAtUtc { get; set; }
}
