using System.Threading.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;

var builder = WebApplication.CreateBuilder(args.Where(arg => arg != "--init-demo" && arg != "--bootstrap-demo-admin").ToArray());
var connection = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=studyabroad.db";
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedEmail = true;
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
// Check security stamps on each authenticated request so role removal can invalidate
// existing cookies on their next request. This adds a database lookup per request.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
// Both authentication and form tokens require HTTPS, including in development.
builder.Services.ConfigureApplicationCookie(CookieSafety.ConfigureIdentity);
builder.Services.AddAntiforgery(CookieSafety.ConfigureAntiforgery);
builder.Services.AddControllersWithViews(options => options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
// Set privacy and MIME-sniffing protections on application responses, including errors.
app.Use(async (context, next) =>
{
    ResponseSecurityHeaders.Apply(context.Response.Headers);
    await next();
});
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
// Dynamic pages share a layout that can contain account-specific navigation. Avoid
// storing anonymous or signed-in endpoint responses in shared caches. Static
// files and HTTPS redirects handled above retain their own caching behavior.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        ResponseSecurityHeaders.ApplyDynamicCachePolicy(context.Response.Headers);
        return Task.CompletedTask;
    });
    await next();
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
// Explicit development-only bootstrap; this never creates or verifies an account.
if (args.Contains("--bootstrap-demo-admin"))
{
    if (args.Contains("--init-demo") || !app.Environment.IsDevelopment() || !builder.Configuration.GetValue<bool>("Bootstrap:AllowNonProduction"))
        throw new InvalidOperationException("Initial admin bootstrap requires an explicit non-production development configuration.");
    var bootstrapEmail = builder.Configuration["Bootstrap:AdminEmail"];
    if (string.IsNullOrWhiteSpace(bootstrapEmail)) throw new InvalidOperationException("Initial admin account is not configured.");
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await using var transaction = await db.Database.BeginTransactionAsync();
    if (!await roles.RoleExistsAsync(AppRoles.Admin) || (await users.GetUsersInRoleAsync(AppRoles.Admin)).Count != 0)
        throw new InvalidOperationException("Initial admin bootstrap is unavailable.");
    var user = await users.FindByEmailAsync(bootstrapEmail);
    if (user is null || !user.EmailConfirmed) throw new InvalidOperationException("A confirmed account is required.");
    var result = await users.AddToRoleAsync(user, AppRoles.Admin);
    if (!result.Succeeded) throw new InvalidOperationException("Initial admin bootstrap failed.");
    db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = user.Id, TargetUserId = user.Id, Action = "BootstrapInitialAdmin" });
    await db.SaveChangesAsync();
    await transaction.CommitAsync();
    Console.WriteLine("Initial non-production administrator role granted. Sign in again.");
    return;
}
// Database creation and demo data are explicit opt-ins intended for a new local database only.
if (args.Contains("--init-demo"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var sqlite = new SqliteConnectionStringBuilder(connection);
    if (string.IsNullOrWhiteSpace(sqlite.DataSource) || sqlite.DataSource == ":memory:" || sqlite.Mode == SqliteOpenMode.Memory || sqlite.DataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Demo initialisation requires a new SQLite file path.");
    // CreateNew is atomic and refuses to overwrite even an empty existing database.
    using (File.Open(sqlite.DataSource, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
    await db.Database.EnsureCreatedAsync();
    await DemoSeeder.SeedAsync(db);
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in AppRoles.All)
    {
        var result = await roleManager.CreateAsync(new IdentityRole(role));
        if (!result.Succeeded) throw new InvalidOperationException("Could not create the demo database roles.");
    }
    Console.WriteLine("A new demo database was created. All catalogue records are fictional samples.");
    return;
}
app.Run();
