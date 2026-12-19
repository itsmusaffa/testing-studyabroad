using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

public class AlumniProfile
{
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    [MaxLength(500)] public string? Introduction { get; set; }
    public bool IsDiscoverable { get; set; }
    // Set only by an administrator, never from the profile input model.
    public bool IsVerifiedByAdmin { get; set; }
}
public enum ConnectStatus { Pending = 1, Accepted = 2, Declined = 3, Cancelled = 4 }
public class ConnectRequest
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string StudentUserId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    [Required, MaxLength(450)] public string AlumniUserId { get; set; } = "";
    public AlumniProfile Alumni { get; set; } = null!;
    public ConnectStatus Status { get; set; } = ConnectStatus.Pending;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
public class AdminAuditEntry
{
    public long Id { get; set; }
    [Required, MaxLength(450)] public string ActorUserId { get; set; } = "";
    [Required, MaxLength(450)] public string TargetUserId { get; set; } = "";
    [Required, MaxLength(50)] public string Action { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public class TutorProfile
{
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    [MaxLength(500)] public string? Expertise { get; set; }
    public int? HourlyRateBdt { get; set; }
    public bool IsDiscoverable { get; set; }
}
public enum BookingStatus { Pending = 1, Accepted = 2, Declined = 3, Cancelled = 4, Completed = 5 }
public class BookingRequest
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string StudentUserId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;
    [Required, MaxLength(450)] public string TutorUserId { get; set; } = "";
    public TutorProfile Tutor { get; set; } = null!;
    public long StartUnixSeconds { get; set; }
    public int DurationMinutes { get; set; }
    // Rotated by rescheduling to isolate messages from earlier accepted sessions.
    public int ConversationVersion { get; set; } = 1;
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public class AlumniExperience
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string AuthorUserId { get; set; } = "";
    public AlumniProfile Author { get; set; } = null!;
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [Required, MaxLength(3000)] public string Body { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public class ConnectionMessage
{
    public long Id { get; set; }
    public int ConnectRequestId { get; set; }
    public ConnectRequest Connection { get; set; } = null!;
    [Required, MaxLength(450)] public string SenderUserId { get; set; } = "";
    public ApplicationUser Sender { get; set; } = null!;
    [Required, MaxLength(2000)] public string Body { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
