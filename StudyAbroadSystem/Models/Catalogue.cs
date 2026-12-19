using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;
public class Country
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    public List<University> Universities { get; set; } = new();
}
public class University
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(120)] public string City { get; set; } = "";
    public int CountryId { get; set; }
    public Country Country { get; set; } = null!;
    public List<Programme> Programmes { get; set; } = new();
    public List<Scholarship> Scholarships { get; set; } = new();
}
public class Programme
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(80)] public string Level { get; set; } = "";
    public int UniversityId { get; set; }
    public University University { get; set; } = null!;
}
public class Scholarship
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    public int UniversityId { get; set; }
    public University University { get; set; } = null!;
}
public class Mentor
{
    public int Id { get; set; }
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(160)] public string Specialty { get; set; } = "";
}
