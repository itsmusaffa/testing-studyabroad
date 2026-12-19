using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;
using StudyAbroadSystem.ViewModels;

namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class FictionalLanguageQuizController : Controller
{
    [HttpGet] public IActionResult Index()
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is null) return Forbid();
        return View(new FictionalQuizPage { Questions = FictionalLanguageQuiz.GetQuestions() });
    }
    [HttpPost, ValidateAntiForgeryToken] public IActionResult Check(Dictionary<int, string>? answers)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is null) return Forbid();
        if (!ModelState.IsValid || !FictionalLanguageQuiz.AreValid(answers))
        {
            ModelState.AddModelError("", "Choose one answer for each of the five questions.");
            return View("Index", new FictionalQuizPage { Questions = FictionalLanguageQuiz.GetQuestions(), Answers = answers ?? new Dictionary<int, string>() });
        }
        var feedback = FictionalLanguageQuiz.Grade(answers!);
        return View("Index", new FictionalQuizPage { Questions = FictionalLanguageQuiz.GetQuestions(), Answers = answers!, Feedback = feedback, CorrectCount = feedback.Count(x => x.IsCorrect) });
    }
}
