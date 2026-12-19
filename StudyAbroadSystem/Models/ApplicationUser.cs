using Microsoft.AspNetCore.Identity;
namespace StudyAbroadSystem.Models;
public class ApplicationUser : IdentityUser
{
    // Unix seconds permit atomic cooldown checks in SQLite without DateTimeOffset comparisons.
    public long VerificationLastSentUnix { get; set; }
    public int VerificationVersion { get; set; }
    public int VerificationAttempts { get; set; }
    public long ResetLastSentUnix { get; set; }
    public int ResetVersion { get; set; }
    public int ResetAttempts { get; set; }
}
