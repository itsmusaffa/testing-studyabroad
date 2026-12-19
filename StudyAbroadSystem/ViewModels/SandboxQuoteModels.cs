namespace StudyAbroadSystem.ViewModels;

public class SandboxQuotePage
{
    public int BookingId { get; init; }
    public long StartUnixSeconds { get; init; }
    public int DurationMinutes { get; init; }
    public int? HourlyRateBdt { get; init; }
    public long? TotalPaisa { get; init; }
}
