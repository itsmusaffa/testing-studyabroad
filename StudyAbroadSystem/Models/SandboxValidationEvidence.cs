using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// Sandbox validation evidence held for reconciliation; not a paid flag or entitlement.
public class SandboxValidationEvidence
{
    public long Id { get; set; }
    public long SandboxPaymentIntentId { get; set; }
    public SandboxPaymentIntent Intent { get; set; } = null!;
    [Required, MaxLength(50)] public string ValidationId { get; set; } = "";
    public DateTimeOffset RecordedAtUtc { get; set; }
}
