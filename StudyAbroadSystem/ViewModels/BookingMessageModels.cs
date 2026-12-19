using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class BookingConversationPage
{
    public int BookingId { get; init; }
    public int ConversationVersion { get; init; }
    public string CurrentUserId { get; init; } = "";
    public IReadOnlyList<BookingMessage> Messages { get; init; } = Array.Empty<BookingMessage>();
    public long? BeforeId { get; init; }
    public long? NextBeforeId { get; init; }
}
public class OwnBookingMessagesPage
{
    public IReadOnlyList<BookingMessage> Messages { get; init; } = Array.Empty<BookingMessage>();
    public long? BeforeId { get; init; }
    public long? NextBeforeId { get; init; }
}
