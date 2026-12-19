using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

public class PracticeInput
{
    [Required, StringLength(100)] public string Label { get; set; } = "";
    [Required, Range(0, 100)] public int? Percentage { get; set; }
}
public class PracticeEditInput : PracticeInput
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Required, StringLength(100)] public string ExpectedLabel { get; set; } = "";
    [Required, Range(0, 100)] public int? ExpectedPercentage { get; set; }
}
public class PracticePage
{
    public PracticeInput Input { get; init; } = new();
    public IReadOnlyList<PracticeAttempt> Attempts { get; init; } = Array.Empty<PracticeAttempt>();
}
