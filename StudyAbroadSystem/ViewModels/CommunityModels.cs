using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;
public class AlumniProfileInput
{
    [Required, StringLength(100)] public string DisplayName { get; set; } = "";
    [StringLength(500)] public string? Introduction { get; set; }
    public bool IsDiscoverable { get; set; }
}
public class AlumniDirectoryPage
{
    public string? Query { get; init; }
    public IReadOnlyList<AlumniProfile> Profiles { get; init; } = Array.Empty<AlumniProfile>();
    public string? AfterProfileId { get; init; }
    public string? NextAfterProfileId { get; init; }
    public IReadOnlyList<ConnectRequest> MyRequests { get; init; } = Array.Empty<ConnectRequest>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class AlumniInboxPage
{
    public IReadOnlyList<ConnectRequest> Requests { get; init; } = Array.Empty<ConnectRequest>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class RoleGrantInput
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(20)] public string Role { get; set; } = "";
    public bool Confirm { get; set; }
}
public class TutorProfileInput
{
    [Required, StringLength(100)] public string DisplayName { get; set; } = "";
    [StringLength(500)] public string? Expertise { get; set; }
    [Range(0, int.MaxValue)] public int? HourlyRateBdt { get; set; }
    public bool IsDiscoverable { get; set; }
}
public class BookingInput
{
    [Required, StringLength(450)] public string TutorUserId { get; set; } = "";
    [Required, StringLength(16)] public string StartUtc { get; set; } = "";
    [Range(1, 1440)] public int DurationMinutes { get; set; }
}
public class RescheduleInput
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    public long ExpectedStartUnixSeconds { get; set; }
    public int ExpectedDurationMinutes { get; set; }
    public int ExpectedConversationVersion { get; set; }
    public BookingStatus ExpectedStatus { get; set; }
    [Required, StringLength(16)] public string StartUtc { get; set; } = "";
    [Range(1, 1440)] public int DurationMinutes { get; set; }
}
public class TutorDirectoryPage
{
    public string? Query { get; init; }
    public IReadOnlyList<TutorProfile> Profiles { get; init; } = Array.Empty<TutorProfile>();
    public string? AfterUserId { get; init; }
    public string? NextAfterUserId { get; init; }
}

public class ExperienceDirectoryPage
{
    public IReadOnlyList<AlumniExperience> Posts { get; init; } = Array.Empty<AlumniExperience>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class OwnExperiencePage
{
    public IReadOnlyList<AlumniExperience> Posts { get; init; } = Array.Empty<AlumniExperience>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class ExperienceInput
{
    public int Id { get; set; }
    public DateTimeOffset? ExpectedUpdatedAtUtc { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(3000)] public string Body { get; set; } = "";
}
public class MessageInput
{
    [Range(1, int.MaxValue)] public int ConnectionId { get; set; }
    [Required, StringLength(2000)] public string Body { get; set; } = "";
}
public class ConversationPage
{
    public int ConnectionId { get; init; }
    public string CurrentUserId { get; init; } = "";
    public IReadOnlyList<ConnectionMessage> Messages { get; init; } = Array.Empty<ConnectionMessage>();
    public long? OlderBeforeId { get; init; }
    public long? CurrentBeforeId { get; init; }
    public bool IsOlderPage { get; init; }
}
