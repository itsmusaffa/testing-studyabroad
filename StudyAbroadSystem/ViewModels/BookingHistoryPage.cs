using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;

public sealed class BookingHistoryPage
{
    public IReadOnlyList<BookingRequest> Requests { get; init; } = Array.Empty<BookingRequest>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
