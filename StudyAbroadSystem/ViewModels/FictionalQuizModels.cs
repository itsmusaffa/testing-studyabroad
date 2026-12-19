namespace StudyAbroadSystem.ViewModels;

public sealed record FictionalQuizOption(string Key, string Label);
public sealed record FictionalQuizQuestion(int Id, string Prompt, IReadOnlyList<FictionalQuizOption> Options);
public sealed record FictionalQuizFeedback(int QuestionId, bool IsCorrect, string Explanation);
public sealed class FictionalQuizPage
{
    public IReadOnlyList<FictionalQuizQuestion> Questions { get; init; } = Array.Empty<FictionalQuizQuestion>();
    public IReadOnlyDictionary<int, string> Answers { get; init; } = new Dictionary<int, string>();
    public IReadOnlyList<FictionalQuizFeedback>? Feedback { get; init; }
    public int? CorrectCount { get; init; }
}
