using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;

public sealed class RetainedMessagePage
{
    public IReadOnlyList<ConnectionMessage> Messages { get; init; } = Array.Empty<ConnectionMessage>();
    public long? BeforeId { get; init; }
    public long? NextBeforeId { get; init; }
}
