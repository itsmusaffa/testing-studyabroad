using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Services;

// Original generic arithmetic examples; not a named exam, official question bank or score.
public static class FictionalQuiz
{
    private sealed record Question(int Id, string Prompt, string A, string B, string C, string Correct, string Explanation);
    private static readonly Question[] Questions =
    [
        new(1, "What is 3 multiplied by 4?", "9", "12", "14", "B", "Three groups of four total twelve."),
        new(2, "What is 25 percent of 80?", "10", "20", "40", "B", "One quarter of eighty is twenty."),
        new(3, "What comes next in the sequence 2, 4, 6?", "8", "9", "10", "A", "The sequence increases by two each time."),
        new(4, "What is the mean of 2, 4 and 6?", "3", "4", "6", "B", "The sum is twelve, divided by three gives four."),
        new(5, "A fictional journey covers 120 km in two hours. What is its average speed?", "40 km/h", "60 km/h", "80 km/h", "B", "Divide 120 kilometres by two hours to get 60 km/h.")
    ];

    public static IReadOnlyList<FictionalQuizQuestion> GetQuestions() => Questions.Select(q => new FictionalQuizQuestion(q.Id, q.Prompt,
        [new("A", q.A), new("B", q.B), new("C", q.C)])).ToArray();

    public static bool AreValid(IReadOnlyDictionary<int, string>? answers) => answers is not null && answers.Count == Questions.Length &&
        Questions.All(q => answers.TryGetValue(q.Id, out var answer) && (answer == "A" || answer == "B" || answer == "C"));

    public static IReadOnlyList<FictionalQuizFeedback> Grade(IReadOnlyDictionary<int, string> answers)
    {
        if (!AreValid(answers)) throw new ArgumentException("Exactly one valid answer per question is required.", nameof(answers));
        return Questions.Select(q => new FictionalQuizFeedback(q.Id, answers[q.Id] == q.Correct, q.Explanation)).ToArray();
    }
}
