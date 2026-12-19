using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class AdminAuditPage
{
    public IReadOnlyList<AdminAuditEntry> Entries { get; init; } = Array.Empty<AdminAuditEntry>();
    public long? NextBeforeId { get; init; }
}
