using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class StudentProfileInput
{
    [Required, StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = "";
}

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
