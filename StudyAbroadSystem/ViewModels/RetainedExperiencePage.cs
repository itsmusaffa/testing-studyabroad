using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;

public sealed class RetainedExperiencePage
{
    public IReadOnlyList<AlumniExperience> Posts { get; init; } = Array.Empty<AlumniExperience>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
