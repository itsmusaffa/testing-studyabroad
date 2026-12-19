using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

// The application has no verified admissions requirements. This tool performs only
// arithmetic on values the student supplies, and does not save those values.
[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class EligibilityController : Controller
{
    [HttpGet] public IActionResult Index() => View(new PercentageComparisonPage());

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Compare(PercentageComparisonInput input)
    {
        if (!input.Percentage.HasValue || input.Percentage < 0 || input.Percentage > 100)
            ModelState.AddModelError("Input.Percentage", "Enter a percentage between 0 and 100.");
        if (!input.Threshold.HasValue || input.Threshold < 0 || input.Threshold > 100)
            ModelState.AddModelError("Input.Threshold", "Enter a threshold between 0 and 100.");
        if (!ModelState.IsValid) return View("Index", new PercentageComparisonPage { Input = input });
        return View("Index", new PercentageComparisonPage
        {
            Input = input,
            AtOrAboveThreshold = input.Percentage!.Value >= input.Threshold!.Value
        });
    }
}
