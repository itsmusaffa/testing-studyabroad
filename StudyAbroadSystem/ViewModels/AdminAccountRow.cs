namespace StudyAbroadSystem.ViewModels;

// Only fields displayed by the administrator directory; do not load Identity
// password hashes, security stamps or recovery state into the view model.
public sealed class AdminAccountRow
{
    public string Id { get; init; } = "";
    public string? Email { get; init; }
    public bool EmailConfirmed { get; init; }
}
