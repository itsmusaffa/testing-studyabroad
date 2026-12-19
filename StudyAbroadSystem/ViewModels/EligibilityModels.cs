using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.ViewModels;

// A non-persisted comparison of two values entered by the student.
public class PercentageComparisonInput
{
    [Required, Range(typeof(decimal), "0", "100")]
    [Display(Name = "Your self-reported percentage")]
    public decimal? Percentage { get; set; }

    [Required, Range(typeof(decimal), "0", "100")]
    [Display(Name = "Percentage threshold you found")]
    public decimal? Threshold { get; set; }
}

public class PercentageComparisonPage
{
    public PercentageComparisonInput Input { get; init; } = new();
    public bool? AtOrAboveThreshold { get; init; }
}
