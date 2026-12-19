using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;
public class ApplicationInput
{
    [Range(1, int.MaxValue)] public int UniversityId { get; set; }
    [Required, StringLength(150)] public string ProgrammeDescription { get; set; } = "";
}
public class ApplicationPage
{
    public ApplicationInput Input { get; init; } = new();
    public IReadOnlyList<ApplicationRecord> Entries { get; init; } = Array.Empty<ApplicationRecord>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
    public IReadOnlyList<University> Universities { get; init; } = Array.Empty<University>();
}
