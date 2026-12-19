using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class StudentProfileInput
{
    [Required, StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = "";
    [StringLength(100)] public string? SubjectInterest { get; set; }
    public string? StudyLevel { get; set; }
    public int? PreferredCountryId { get; set; }
    public string? ExpectedProfileKey { get; set; }
    public int ExpectedRevision { get; set; }
    // Server-loaded options, never persisted from client binding.
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public IReadOnlyList<StudentCountryOption> Countries { get; set; } = Array.Empty<StudentCountryOption>();
}
public sealed record StudentCountryOption(int Id, string Name);

public class ShortlistComparisonPage
{
    public IReadOnlyList<University> Universities { get; init; } = Array.Empty<University>();
    public int? AfterId { get; init; }
    public int? NextAfterId { get; init; }
}

public class ShortlistPage
{
    public IReadOnlyList<UniversityShortlistEntry> Entries { get; init; } = Array.Empty<UniversityShortlistEntry>();
}
