using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.Models;

// Student data must be accessed only through server-side ownership checks.
public class StudentProfile
{
    [Required, MaxLength(450)]
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = "";
    [MaxLength(100)] public string? SubjectInterest { get; set; }
    [MaxLength(20)] public string? StudyLevel { get; set; }
    public int? PreferredCountryId { get; set; }
    public Country? PreferredCountry { get; set; }
    // Per-creation identity distinguishes a recreated profile from an older revision 1.
    [Required, MaxLength(32)] public string ProfileKey { get; set; } = Guid.NewGuid().ToString("N");
    public int Revision { get; set; } = 1;
}

public class UniversityShortlistEntry
{
    public int Id { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    public int UniversityId { get; set; }
    public University University { get; set; } = null!;

    // Set by the server; future input models must not accept this value from a client.
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

// Personal planning records are user-authored notes, not verified admissions decisions.
public enum PlanningCategory { Application = 1, Document = 2, TestPreparation = 3, SopReview = 4, Eligibility = 5 }
public enum PlanningStatus { NotStarted = 1, InProgress = 2, Complete = 3 }

public class PlanningEntry
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public PlanningCategory Category { get; set; }
    public PlanningStatus Status { get; set; } = PlanningStatus.NotStarted;
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string? Notes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
