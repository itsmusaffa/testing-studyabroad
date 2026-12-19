using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;

public class NotificationPage
{
    public IReadOnlyList<UserNotification> Items { get; init; } = Array.Empty<UserNotification>();
    public long? BeforeId { get; init; }
    public long? NextBeforeId { get; init; }
}
