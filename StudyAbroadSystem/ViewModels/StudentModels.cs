using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class StudentProfileInput
{
    [Required, StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = "";
}

public class ShortlistPage
{
    public IReadOnlyList<UniversityShortlistEntry> Entries { get; init; } = Array.Empty<UniversityShortlistEntry>();
}
