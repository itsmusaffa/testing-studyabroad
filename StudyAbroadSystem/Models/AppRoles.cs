namespace StudyAbroadSystem.Models;

public static class AppRoles
{
    public const string Student = "Student";
    public const string Tutor = "Tutor";
    public const string Alumni = "Alumni";
    public const string Admin = "Admin";
    public static readonly string[] All = [Student, Tutor, Alumni, Admin];
}
