namespace StudyAbroadSystem.ViewModels;

// Counts are personal records, not verified admissions or completed services.
public class DashboardPage
{
    public int ShortlistedInstitutions { get; init; }
    public int Applications { get; init; }
    public int Documents { get; init; }
    public int OpenPlanningItems { get; init; }
    public int UnreadNotifications { get; init; }
    public int PracticeAttempts { get; init; }
    public int SopDrafts { get; init; }
    public int OpenBookings { get; init; }
}
