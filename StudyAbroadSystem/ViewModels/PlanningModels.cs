using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;
public class PlanningInput
{
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required] public PlanningCategory? Category { get; set; }
    [StringLength(1000)] public string? Notes { get; set; }
}
public class PlanningEditInput : PlanningInput
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Required] public DateTimeOffset? ExpectedUpdatedAtUtc { get; set; }
}
public class PlanningPage
{
    public IReadOnlyList<PlanningEntry> Entries { get; init; } = Array.Empty<PlanningEntry>();
    public PlanningInput Input { get; init; } = new();
    public PlanningCategory? Filter { get; init; }
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
