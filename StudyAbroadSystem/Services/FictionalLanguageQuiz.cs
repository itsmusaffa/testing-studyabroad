using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Services;

// Original short language examples, not an official exam or assessment.
public static class FictionalLanguageQuiz
{
    private sealed record Question(int Id, string Prompt, string A, string B, string C, string Correct, string Explanation);
    private static readonly Question[] Questions =
    [
        new(1, "Choose the sentence with standard subject-verb agreement.", "The student reads every day.", "The student walk to the library.", "The student are ready.", "A", "A singular subject takes 'reads' in this present-tense sentence."),
        new(2, "The library stayed open although it rained. What happened?", "The rain closed the library.", "The library remained open despite the rain.", "The library had never opened.", "B", "Although introduces a contrast: the library stayed open despite rain."),
        new(3, "Complete the sentence: They ___ the fictional exercise already.", "has complete", "is completing yesterday", "have completed", "C", "With 'they', the present perfect is 'have completed'."),
        new(4, "Lina chose the quiet room because she wanted to concentrate. Why did she choose it?", "She wanted to concentrate.", "She wanted a louder room.", "She needed to leave immediately.", "A", "The clause after 'because' gives her reason."),
        new(5, "Mira planned to visit the fictional library on Friday, but went on Thursday when it opened early. When did she visit?", "Friday", "Thursday", "Saturday", "B", "The sentence says she went on Thursday instead.")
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
