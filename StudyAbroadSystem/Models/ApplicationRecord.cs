using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// A student's self-reported record; this never submits an application to an institution.
public enum ReportedApplicationStatus { Planning = 1, Submitted = 2, OutcomeReceived = 3, Withdrawn = 4 }
public class ApplicationRecord
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public int UniversityId { get; set; }
    public University University { get; set; } = null!;
    [Required, MaxLength(150)] public string ProgrammeDescription { get; set; } = "";
    public ReportedApplicationStatus Status { get; set; } = ReportedApplicationStatus.Planning;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
