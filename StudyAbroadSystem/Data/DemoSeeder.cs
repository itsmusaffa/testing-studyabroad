using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.Data;
public static class DemoSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        // Country names are real; all institutions and accompanying data are fictional.
        string[] names = ["Australia", "Canada", "France", "Germany", "Japan", "Netherlands", "United Kingdom", "United States"];
        foreach (var name in names)
        {
            var country = new Country { Name = name };
            for (var i = 1; i <= 3; i++)
            {
                var university = new University { Name = $"Sample {name} University {i}", City = "Sample city" };
                university.Programmes.Add(new Programme { Name = "Sample Business Studies", Level = "Undergraduate" });
                university.Programmes.Add(new Programme { Name = "Sample Computing Studies", Level = "Postgraduate" });
                university.Scholarships.Add(new Scholarship { Name = "Sample Study Award" });
                country.Universities.Add(university);
            }
            db.Countries.Add(country);
        }
        for (var i = 1; i <= 8; i++) db.Mentors.Add(new Mentor { Name = $"Sample Mentor {i}", Specialty = "Sample study planning" });
        await db.SaveChangesAsync();
    }
}
