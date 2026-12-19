using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
namespace StudyAbroadSystem.Controllers;
public class CatalogController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int? countryId)
    {
        q = q?.Trim();
        if (q?.Length > 100) q = q[..100];
        var query = db.Universities.AsNoTracking().Include(x => x.Country).AsQueryable();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Name.Contains(q) || x.Country.Name.Contains(q));
        if (countryId.HasValue) query = query.Where(x => x.CountryId == countryId);
        ViewBag.Countries = await db.Countries.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        ViewBag.Query = q;
        ViewBag.CountryId = countryId;
        return View(await query.OrderBy(x => x.Name).Take(100).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Universities.AsNoTracking().Include(x => x.Country).Include(x => x.Programmes).Include(x => x.Scholarships).FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : View(item);
    }
    [HttpGet] public async Task<IActionResult> Programmes(string? q, int? countryId, string? level)
    {
        q = q?.Trim();
        if (q?.Length > 100) q = q[..100];
        level = level?.Trim();
        if (level?.Length > 80) return BadRequest();
        var query = db.Programmes.AsNoTracking().Include(x => x.University).ThenInclude(x => x.Country).AsQueryable();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Name.Contains(q) || x.University.Name.Contains(q) || x.University.Country.Name.Contains(q));
        if (countryId.HasValue) query = query.Where(x => x.University.CountryId == countryId);
        if (!string.IsNullOrEmpty(level)) query = query.Where(x => x.Level == level);
        ViewBag.Query = q;
        ViewBag.CountryId = countryId;
        ViewBag.Level = level;
        ViewBag.Countries = await db.Countries.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        ViewBag.Levels = await db.Programmes.AsNoTracking().Select(x => x.Level).Distinct().OrderBy(x => x).ToListAsync();
        return View(await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Take(100).ToListAsync());
    }
    [HttpGet] public async Task<IActionResult> Scholarships(string? q, int? countryId)
    {
        q = q?.Trim();
        if (q?.Length > 100) q = q[..100];
        var query = db.Scholarships.AsNoTracking().Include(x => x.University).ThenInclude(x => x.Country).AsQueryable();
        if (!string.IsNullOrEmpty(q)) query = query.Where(x => x.Name.Contains(q) || x.University.Name.Contains(q) || x.University.Country.Name.Contains(q));
        if (countryId.HasValue) query = query.Where(x => x.University.CountryId == countryId);
        ViewBag.Query = q;
        ViewBag.CountryId = countryId;
        ViewBag.Countries = await db.Countries.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return View(await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Take(100).ToListAsync());
    }
    public async Task<IActionResult> Mentors() => View(await db.Mentors.AsNoTracking().OrderBy(x => x.Name).ToListAsync());
}
