using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;
public enum NotificationTarget { StudentBookings = 1, TutorBookings = 2, StudentConnections = 3, AlumniConnections = 4, AlumniProfile = 5 }
public class UserNotification
{
    public long Id { get; set; }
    [Required, MaxLength(450)] public string RecipientUserId { get; set; } = "";
    public ApplicationUser Recipient { get; set; } = null!;
    [Required, MaxLength(200)] public string Message { get; set; } = "";
    public NotificationTarget Target { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
