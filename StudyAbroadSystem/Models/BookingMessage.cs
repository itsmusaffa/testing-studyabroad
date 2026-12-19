using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.Models;

// Fictional-only in-app messages tied to a booking, not an email or meeting service.
public class BookingMessage
{
    public long Id { get; set; }
    public int BookingRequestId { get; set; }
    public int ConversationVersion { get; set; }
    public BookingRequest Booking { get; set; } = null!;
    [Required, MaxLength(450)] public string SenderUserId { get; set; } = "";
    public ApplicationUser Sender { get; set; } = null!;
    [Required, MaxLength(2000)] public string Body { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
