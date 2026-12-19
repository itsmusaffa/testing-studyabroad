using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[Authorize(Roles = AppRoles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class FictionalQuizController : Controller
{
    [HttpGet] public IActionResult Index()
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is null) return Forbid();
        return View(new FictionalQuizPage { Questions = FictionalQuiz.GetQuestions() });
    }
    [HttpPost, ValidateAntiForgeryToken] public IActionResult Check(Dictionary<int, string>? answers)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is null) return Forbid();
        if (!ModelState.IsValid || !FictionalQuiz.AreValid(answers))
        {
            ModelState.AddModelError("", "Choose one answer for each of the five questions.");
            return View("Index", new FictionalQuizPage { Questions = FictionalQuiz.GetQuestions(), Answers = answers ?? new Dictionary<int, string>() });
        }
        var feedback = FictionalQuiz.Grade(answers!);
        return View("Index", new FictionalQuizPage { Questions = FictionalQuiz.GetQuestions(), Answers = answers!, Feedback = feedback, CorrectCount = feedback.Count(x => x.IsCorrect) });
    }
}
