// Dependency-free executable integration checks; the SQLite database exists only in memory.
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using StudyAbroadSystem.Controllers;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;
using StudyAbroadSystem.ViewModels;

var failures = new List<string>();
var total = 0;
await Run("profile uses the authenticated user", ProfileIsOwned);
await Run("fictional student profiles validate interests and reject stale saves", StudentProfileRevision);
await Run("shortlist rejects another user's entry", CannotRemoveAnotherUsersEntry);
await Run("shortlist reads are owner scoped", ReadsAreOwnerScoped);
await Run("shortlist prevents duplicate user and university pairs", DuplicateIsRejected);
await Run("student endpoints declare authorisation and antiforgery", SecurityAttributesDeclared);
await Run("authentication and antiforgery cookies require HTTPS", CookieSafetyOptions);
await Run("response security header defaults are restrictive", SecurityHeaderValues);
await Run("fictional demo seed has expected records and no accounts", DemoSeedIsFictionalAndComplete);
await Run("profile database check rejects whitespace", EmptyProfileIsRejected);
await Run("shortlists require an existing user", MissingOwnerIsRejected);
await Run("restrict prevents deleting an owner with saved data", OwnerDeletionIsRestricted);
await Run("two users can shortlist the same institution", SeparateUsersCanSaveSameUniversity);
await Run("planning records use the authenticated owner", PlanningRecordIsOwned);
await Run("planning records cannot be updated by another user", PlanningRecordRejectsOtherUser);
await Run("planning rejects invalid categories and progress", PlanningRejectsInvalidValues);
await Run("Identity confirmation, student role and reset token replay", IdentityConfirmationAndReplay);
await Run("SMTP configuration rejects missing or malformed sender", SmtpConfigurationValidation);
await Run("application tracker enforces owner isolation", ApplicationOwnerIsolation);
await Run("application history pagination is owner scoped and stable", ApplicationPagination);
await Run("application tracker refuses stale and invalid status changes", ApplicationStatusValidation);
await Run("planning status and confirmed deletion reject stale or foreign records", PlanningMaintenance);
await Run("application description and confirmed deletion reject stale or foreign records", ApplicationMaintenance);
await Run("alumni connection is owner-scoped and state-checked", AlumniConnectionState);
await Run("connection history pages stay scoped and permit old disconnects", AlumniConnectionPagination);
await Run("alumni profile pages retain eligibility and separate history cursor", AlumniDirectoryPagination);
await Run("hidden alumni profiles do not appear in the directory", HiddenAlumniAreNotDiscoverable);
await Run("admin role grant is restricted and audited", AdminGrantIsAudited);
await Run("role removal blocks active work, hides profiles and rotates security stamps", AdminRoleRemoval);
await Run("sandbox tutor rate decisions require eligible tutor and current version", TutorRateApproval);
await Run("fictional sandbox estimates use current approved rates and booking ownership", SandboxQuotesAreScoped);
await Run("sandbox validation rejects untrusted or inconsistent provider responses", SandboxValidationIsFailClosed);
await Run("unwired sandbox callback parser rejects ambiguous identifiers", SandboxCallbackParsing);
await Run("sandbox snapshots and inert intents enforce ownership and repeat handling", SandboxPriceSnapshotsAreScoped);
await Run("sandbox claim review is restricted and paginated", SandboxReviewIsRestricted);
await Run("sandbox session client rejects unsafe redirects and ambiguous responses", SandboxSessionIsFailClosed);
await Run("unwired sandbox dispatch claims once and holds unknown outcomes", SandboxDispatchIsClaimedOnce);
await Run("local FAQ returns no invented answer for unknown search", FaqUnknownReturnsEmpty);
await Run("booking state changes require the owning tutor", BookingOwnerAndState);
await Run("booking cancel and completion reject stale snapshots", BookingCancelCompletionSnapshots);
await Run("student and tutor booking history pages are scoped", BookingHistoryPagination);
await Run("booking requests require current confirmed tutor eligibility", BookingRequiresEligibleTutor);
await Run("overlapping tutor bookings cannot both be accepted", BookingRejectsOverlap);
await Run("student rescheduling releases acceptance and awaits review", BookingRescheduleResetsStatus);
await Run("accepted tutor session messages are participant scoped and deletable", BookingMessagePrivacy);
await Run("tutor profile visibility is controlled by its owner", TutorProfileVisibility);
await Run("tutor directory pages retain search and eligibility", TutorDirectoryPagination);
await Run("alumni profile defaults to private for its owner", AlumniProfileIsOwnerScoped);
await Run("comparison includes only the current student's shortlist", ComparisonIsOwnerScoped);
await Run("comparison pages expose all shortlisted sample institutions", ComparisonPagination);
await Run("experience posts respect ownership and discoverability", ExperiencesRespectPrivacy);
await Run("experience directory pages retain visibility filters", ExperienceDirectoryPagination);
await Run("own experience pages expose older posts without other authors", OwnExperiencePagination);
await Run("former alumni can privately review and delete their retained posts", RetainedExperiencePrivacy);
await Run("admin verification requires a different confirmed alumni account", AlumniVerificationIsAudited);
await Run("document metadata is owner scoped and stale edits are rejected", DocumentMetadataOwnership);
await Run("document metadata pagination is owner scoped and stable", DocumentPagination);
await Run("notification inbox, read and deletion are owner scoped", NotificationsArePrivate);
await Run("notification history is owner scoped and cursor paginated", NotificationPagination);
await Run("messages require accepted connection membership and stop after disconnect", ConversationPrivacy);
await Run("message history pages stay scoped and stable when new messages arrive", ConversationPagination);
await Run("only senders can confirm deletion and export accepted conversations", ConversationDeletion);
await Run("former participants can manage only their retained sent messages", RetainedMessagesArePrivate);
await Run("dashboard counts only the current student's records", DashboardIsOwnerScoped);
await Run("scholarship discovery filters sample records", ScholarshipDiscoveryFilters);
await Run("planning category filters preserve owner isolation", PlanningCategoryFilter);
await Run("planning pages retain category and owner scope", PlanningPagination);
await Run("programme discovery combines search, destination and level filters", ProgrammeDiscoveryFilters);
await Run("planning edit enforces ownership and validates input", PlanningEditOwnership);
await Run("percentage comparison validates user-supplied values", PercentageComparisonValidation);
await Run("practice records are owner scoped and validated", PracticeRecordsAreOwnerScoped);
await Run("practice history pages keep older records owner scoped", PracticeHistoryPagination);
await Run("fictional quiz checks complete valid answers without saving results", FictionalQuizIsGraded);
await Run("fictional language quiz validates and grades without saving results", FictionalLanguageQuizIsGraded);
await Run("starter checklist is limited to the authenticated owner and allowed categories", PlanningStarterChecklist);
await Run("booking request actions preserve their route and request view", BookingRequestActionNames);
await Run("fictional SOP drafts are owner scoped and reject stale edits", SopDraftOwnershipAndConcurrency);
await Run("SOP draft pages omit bodies and expose older owner records", SopDraftPagination);
await Run("fictional SOP export and deletion require ownership and current revision", SopExportAndDeletion);
await Run("practice edit and delete enforce ownership and revisions", PracticeEditAndDelete);
await Run("admin audit history is paginated and restricted", AdminAuditPagination);
await Run("admin account directory pages preserve search", AdminAccountPagination);
await Run("fictional SOP review requires consent and current draft revision", SopReviewConsentAndRevision);
await Run("SOP review history exposes old revocable requests only to draft owner", SopReviewHistoryPagination);
await Run("SOP tutor invitation pagination preserves eligibility", SopTutorPagination);
await Run("tutor SOP review inbox paginates without exposing other or revoked requests", SopTutorInboxPagination);
Console.WriteLine($"{total - failures.Count}/{total} checks passed.");
if (failures.Count > 0) { foreach (var failure in failures) Console.Error.WriteLine(failure); return 1; }
return 0;

async Task Run(string name, Func<Task> test)
{
    total++;
    try { await test(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures.Add($"FAIL {name}: {ex.GetType().Name}: {ex.Message}"); }
}

static async Task<(SqliteConnection Connection, ApplicationDbContext Db)> Setup()
{
    var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
    await connection.OpenAsync();
    var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
    var db = new ApplicationDbContext(options);
    await db.Database.EnsureCreatedAsync();
    db.Users.AddRange(new ApplicationUser { Id = "student-a", UserName = "a@example.invalid" }, new ApplicationUser { Id = "student-b", UserName = "b@example.invalid" });
    var country = new Country { Name = "Sample country" };
    country.Universities.Add(new University { Name = "Sample university", City = "Sample city" });
    db.Countries.Add(country);
    await db.SaveChangesAsync();
    return (connection, db);
}
static StudentController Controller(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
    return new StudentController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

static async Task StudentProfileRevision()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var owner = Controller(db, "student-a");
        var countryId = await db.Countries.Select(x => x.Id).SingleAsync();
        Require(await owner.Profile(new StudentProfileInput { DisplayName = " Sample ", SubjectInterest = " Fictional science ", StudyLevel = "Masters", PreferredCountryId = countryId }) is RedirectToActionResult, "Profile creation failed.");
        db.ChangeTracker.Clear();
        var created = await db.StudentProfiles.AsNoTracking().SingleAsync();
        Require(created.UserId == "student-a" && created.Revision == 1 && created.SubjectInterest == "Fictional science" && created.StudyLevel == "Masters" && created.PreferredCountryId == countryId, "Fictional profile values were incorrect.");
        var duplicate = Controller(db, "student-a");
        Require(await duplicate.Profile(new StudentProfileInput { DisplayName = "Duplicate" }) is ViewResult && !duplicate.ModelState.IsValid, "Concurrent first save overwrote an existing profile.");
        var update = Controller(db, "student-a");
        Require(await update.Profile(new StudentProfileInput { DisplayName = "Updated", SubjectInterest = "", StudyLevel = "Doctoral", ExpectedProfileKey = created.ProfileKey, ExpectedRevision = 1 }) is RedirectToActionResult, "Profile update failed.");
        var stale = Controller(db, "student-a");
        Require(await stale.Profile(new StudentProfileInput { DisplayName = "Stale", ExpectedProfileKey = created.ProfileKey, ExpectedRevision = 1 }) is ViewResult && !stale.ModelState.IsValid, "Stale profile update was accepted.");
        var invalid = Controller(db, "student-b");
        var invalidView = await invalid.Profile(new StudentProfileInput { DisplayName = "Other", StudyLevel = "Invented", PreferredCountryId = int.MaxValue }) as ViewResult;
        Require(invalidView?.Model is StudentProfileInput { Countries.Count: 1 } && !invalid.ModelState.IsValid && invalid.ModelState.ContainsKey(nameof(StudentProfileInput.PreferredCountryId)), "Invalid values were accepted or country choices were lost.");
        var current = await db.StudentProfiles.AsNoTracking().SingleAsync();
        Require(current.UserId == "student-a" && current.DisplayName == "Updated" && current.StudyLevel == "Doctoral" && current.SubjectInterest is null && current.PreferredCountryId is null && current.Revision == 2, "A stale or foreign action changed the profile.");
        Require(await Controller(db, "student-b").Profile() is ViewResult { Model: StudentProfileInput { ExpectedRevision: 0, DisplayName: "" } }, "Another student's profile was returned.");
        var universityId = await db.Universities.Select(x => x.Id).SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = universityId }); await db.SaveChangesAsync();
        Require(await Controller(db, "student-b").DeleteProfile(created.ProfileKey, 2, true) is NotFoundResult && await Controller(db, "student-a").DeleteProfile(created.ProfileKey, 2, false) is BadRequestResult, "Another student deleted the profile or confirmation was bypassed.");
        Require(await Controller(db, "student-a").DeleteProfile(created.ProfileKey, 1, true) is RedirectToActionResult && await db.StudentProfiles.AsNoTracking().AnyAsync(x => x.UserId == "student-a"), "A stale deletion removed the profile.");
        Require(await Controller(db, "student-a").DeleteProfile(created.ProfileKey, 2, true) is RedirectToActionResult && !await db.StudentProfiles.AsNoTracking().AnyAsync(x => x.UserId == "student-a") && await db.UniversityShortlistEntries.AnyAsync(x => x.UserId == "student-a"), "Confirmed profile deletion failed or removed another record.");
        Require(await Controller(db, "student-a").Profile(new StudentProfileInput { DisplayName = "Recreated" }) is RedirectToActionResult, "Profile recreation failed.");
        var recreated = await db.StudentProfiles.AsNoTracking().SingleAsync();
        Require(recreated.ProfileKey != created.ProfileKey && recreated.Revision == 1, "Recreated profile did not get a distinct identity.");
        Require(await Controller(db, "student-a").DeleteProfile(created.ProfileKey, 1, true) is RedirectToActionResult && await db.StudentProfiles.AsNoTracking().AnyAsync(x => x.UserId == "student-a"), "Old deletion removed a recreated profile.");
        var oldSave = Controller(db, "student-a");
        Require(await oldSave.Profile(new StudentProfileInput { DisplayName = "Stale old profile", ExpectedProfileKey = created.ProfileKey, ExpectedRevision = 1 }) is ViewResult && !oldSave.ModelState.IsValid, "Old form modified a recreated profile.");
        Require(Attribute.IsDefined(typeof(StudentController).GetMethod("DeleteProfile")!, typeof(ValidateAntiForgeryTokenAttribute)), "Profile deletion antiforgery declaration missing.");
    }
}
static async Task ProfileIsOwned()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var result = await Controller(db, "student-a").Profile(new StudentProfileInput { DisplayName = "  Sample  " });
        Require(result is RedirectToActionResult, "Expected redirect after save.");
        var profile = await db.StudentProfiles.SingleAsync();
        Require(profile.UserId == "student-a" && profile.DisplayName == "Sample", "Profile owner or value incorrect.");
    }
}
static async Task CannotRemoveAnotherUsersEntry()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        var entry = new UniversityShortlistEntry { UserId = "student-b", UniversityId = university.Id };
        db.UniversityShortlistEntries.Add(entry); await db.SaveChangesAsync();
        var result = await Controller(db, "student-a").RemoveFromShortlist(entry.Id);
        Require(result is NotFoundResult && await db.UniversityShortlistEntries.CountAsync() == 1, "Another user's record was removed or disclosed.");
    }
}
static async Task ReadsAreOwnerScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-b", UniversityId = university.Id });
        await db.SaveChangesAsync();
        var result = await Controller(db, "student-a").Shortlist() as ViewResult;
        Require(result?.Model is ShortlistPage page && page.Entries.Count == 0, "Another user's shortlist was visible.");
    }
}
static async Task DuplicateIsRejected()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = university.Id });
        await db.SaveChangesAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = university.Id });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 }) { return; }
        throw new InvalidOperationException("Duplicate was accepted.");
    }
}
static async Task DemoSeedIsFictionalAndComplete()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
    await connection.OpenAsync();
    var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
    await using var db = new ApplicationDbContext(options);
    await db.Database.EnsureCreatedAsync();
    await DemoSeeder.SeedAsync(db);
    Require(await db.Countries.CountAsync() == 8, "Expected 8 countries.");
    Require(await db.Universities.CountAsync() == 24, "Expected 24 sample institutions.");
    Require(await db.Programmes.CountAsync() == 48, "Expected 48 sample programmes.");
    Require(await db.Scholarships.CountAsync() == 24, "Expected 24 sample scholarships.");
    Require(await db.Mentors.CountAsync() == 8, "Expected 8 sample mentors.");
    Require(await db.Users.CountAsync() == 0, "The demo seeder must not provision accounts.");
    Require(await db.Universities.AllAsync(x => x.Name.StartsWith("Sample ")), "Institution not labelled as sample.");
    Require(await db.Programmes.AllAsync(x => x.Name.StartsWith("Sample ")), "Programme not labelled as sample.");
    Require(await db.Scholarships.AllAsync(x => x.Name.StartsWith("Sample ")), "Scholarship not labelled as sample.");
    Require(await db.Mentors.AllAsync(x => x.Name.StartsWith("Sample ")), "Mentor not labelled as sample.");
}
static async Task EmptyProfileIsRejected()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.StudentProfiles.Add(new StudentProfile { UserId = "student-a", DisplayName = "   " });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 275 }) { return; }
        throw new InvalidOperationException("A whitespace-only display name was accepted.");
    }
}
static async Task MissingOwnerIsRejected()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "missing-user", UniversityId = university.Id });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 787 }) { return; }
        throw new InvalidOperationException("A shortlist entry with a missing owner was accepted.");
    }
}
static async Task OwnerDeletionIsRestricted()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.StudentProfiles.Add(new StudentProfile { UserId = "student-a", DisplayName = "Sample Student" });
        await db.SaveChangesAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM [AspNetUsers] WHERE [Id] = $id";
        command.Parameters.AddWithValue("$id", "student-a");
        try { await command.ExecuteNonQueryAsync(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            Require(await db.StudentProfiles.CountAsync() == 1, "Profile disappeared after restricted delete.");
            Require(await db.Users.AnyAsync(x => x.Id == "student-a"), "Owner disappeared after restricted delete.");
            return;
        }
        throw new InvalidOperationException("An owner with a profile was deleted.");
    }
}
static async Task SeparateUsersCanSaveSameUniversity()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.AddRange(
            new UniversityShortlistEntry { UserId = "student-a", UniversityId = university.Id },
            new UniversityShortlistEntry { UserId = "student-b", UniversityId = university.Id });
        await db.SaveChangesAsync();
        Require(await db.UniversityShortlistEntries.CountAsync() == 2, "Both owners should be able to save the institution.");
    }
}
static PlanningController Planning(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
    return new PlanningController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static async Task PlanningRecordIsOwned()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var result = await Planning(db, "student-a").Create(new PlanningInput { Title = "  Sample reminder  ", Category = PlanningCategory.Application });
        Require(result is RedirectToActionResult, "Expected a redirect after creation.");
        var entry = await db.PlanningEntries.SingleAsync();
        Require(entry.UserId == "student-a" && entry.Title == "Sample reminder" && entry.Status == PlanningStatus.NotStarted, "Owner or default progress is incorrect.");
        var otherView = await Planning(db, "student-b").Index() as ViewResult;
        Require(otherView?.Model is PlanningPage page && page.Entries.Count == 0, "Another account could see the reminder.");
    }
}
static async Task PlanningRecordRejectsOtherUser()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var item = new PlanningEntry { UserId = "student-b", Title = "Sample reminder", Category = PlanningCategory.Document };
        db.PlanningEntries.Add(item); await db.SaveChangesAsync();
        var result = await Planning(db, "student-a").SetStatus(item.Id, PlanningStatus.Complete, item.UpdatedAtUtc);
        Require(result is NotFoundResult && item.Status == PlanningStatus.NotStarted, "Another user's status was changed or disclosed.");
    }
}
static async Task PlanningRejectsInvalidValues()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var controller = Planning(db, "student-a");
        var result = await controller.Create(new PlanningInput { Title = "Sample", Category = (PlanningCategory)999 });
        Require(result is ViewResult && await db.PlanningEntries.CountAsync() == 0, "Invalid category was accepted.");
        Require(await Planning(db, "student-a").SetStatus(1, (PlanningStatus)999, DateTimeOffset.UtcNow) is BadRequestResult, "Invalid status was accepted.");
    }
}
static async Task SmtpConfigurationValidation()
{
    static SmtpEmailSender Sender(string? username, string? password, string? from)
    {
        var values = new Dictionary<string, string?> { ["Smtp:Username"] = username, ["Smtp:Password"] = password, ["Smtp:From"] = from };
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new SmtpEmailSender(config);
    }
    var invalid = Sender("synthetic-user", "synthetic-secret", "not-an-address");
    Require(!invalid.IsConfigured && !Sender(null, "synthetic-secret", "sender@example.invalid").IsConfigured && !Sender("synthetic-user", " ", "sender@example.invalid").IsConfigured, "Incomplete or invalid SMTP configuration was accepted.");
    Require(Sender("synthetic-user", "synthetic-secret", "sender@example.invalid").IsConfigured, "Syntactically valid synthetic SMTP configuration was rejected.");
    try { await invalid.SendAsync("recipient@example.invalid", "Synthetic subject", "Synthetic body"); }
    catch (InvalidOperationException) { return; }
    throw new InvalidOperationException("Invalid configuration attempted SMTP delivery.");
}
static async Task IdentityConfirmationAndReplay()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
    await connection.OpenAsync();
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDataProtection();
    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
    services.AddIdentity<ApplicationUser, IdentityRole>(options => options.SignIn.RequireConfirmedEmail = true)
        .AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
    await using var provider = services.BuildServiceProvider();
    using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
    await db.Database.EnsureCreatedAsync();
    Require((await roles.CreateAsync(new IdentityRole(AppRoles.Student))).Succeeded, "Student role setup failed.");
    var user = new ApplicationUser { UserName = "fictional@example.invalid", Email = "fictional@example.invalid" };
    Require((await users.CreateAsync(user, "LongSynthetic1!Password")).Succeeded, "Synthetic account creation failed.");
    Require((await users.AddToRoleAsync(user, AppRoles.Student)).Succeeded, "Student role assignment failed.");
    Require(await users.IsInRoleAsync(user, AppRoles.Student), "Student role missing.");
    Require(!await signIn.CanSignInAsync(user), "An unconfirmed account was permitted to sign in.");
    var confirmation = await users.GenerateEmailConfirmationTokenAsync(user);
    Require((await users.ConfirmEmailAsync(user, confirmation)).Succeeded, "Identity confirmation failed.");
    Require(await signIn.CanSignInAsync(user), "Confirmed synthetic account could not sign in.");
    var reset = await users.GeneratePasswordResetTokenAsync(user);
    Require((await users.ResetPasswordAsync(user, reset, "OtherSynthetic2!Password")).Succeeded, "Reset failed.");
    Require(!(await users.ResetPasswordAsync(user, reset, "ThirdSynthetic3!Password")).Succeeded, "Reset token replay was accepted.");
}
static ApplicationsController Applications(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
    return new ApplicationsController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static async Task ApplicationPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var universityId = (await db.Universities.SingleAsync()).Id;
        for (var i = 0; i < 205; i++) db.ApplicationRecords.Add(new ApplicationRecord { UserId = "student-a", UniversityId = universityId, ProgrammeDescription = $"Fictional {i}" });
        db.ApplicationRecords.Add(new ApplicationRecord { UserId = "student-b", UniversityId = universityId, ProgrammeDescription = "Other fictional application" });
        await db.SaveChangesAsync();
        var owner = Applications(db, "student-a");
        var first = (await owner.Index() as ViewResult)?.Model as ApplicationPage;
        Require(first is not null && first.Entries.Count == 200 && first.NextBeforeId.HasValue && first.Entries.All(x => x.UserId == "student-a"), "Latest application page was incorrect or leaked records.");
        var cursor = first!.NextBeforeId!.Value;
        var ids = first.Entries.Select(x => x.Id).ToHashSet();
        db.ApplicationRecords.Add(new ApplicationRecord { UserId = "student-a", UniversityId = universityId, ProgrammeDescription = "New fictional application" });
        await db.SaveChangesAsync();
        var older = (await owner.Index(cursor) as ViewResult)?.Model as ApplicationPage;
        Require(older is not null && older.Entries.Count == 5 && !older.NextBeforeId.HasValue && older.Entries.All(x => x.UserId == "student-a" && x.Id < cursor && !ids.Contains(x.Id)), "Older application page was incorrect.");
        var other = (await Applications(db, "student-b").Index(cursor) as ViewResult)?.Model as ApplicationPage;
        Require(other is not null && other.Entries.All(x => x.UserId == "student-b"), "Another owner could read applications using a cursor.");
        Require(await owner.Index(0) is BadRequestResult, "Invalid application cursor was accepted.");
    }
}
static async Task ApplicationOwnerIsolation()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        var record = new ApplicationRecord { UserId = "student-b", UniversityId = university.Id, ProgrammeDescription = "Fictional programme" };
        db.ApplicationRecords.Add(record); await db.SaveChangesAsync();
        var page = await Applications(db, "student-a").Index() as ViewResult;
        Require(page?.Model is ApplicationPage data && data.Entries.Count == 0, "Another user's application was visible.");
        var result = await Applications(db, "student-a").SetStatus(record.Id, ReportedApplicationStatus.Planning, ReportedApplicationStatus.Submitted, record.UpdatedAtUtc);
        Require(result is NotFoundResult, "Another user's application was updated or disclosed.");
        Require((await db.ApplicationRecords.AsNoTracking().SingleAsync()).Status == ReportedApplicationStatus.Planning, "Another user's status changed.");
    }
}
static async Task ApplicationStatusValidation()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        var record = new ApplicationRecord { UserId = "student-a", UniversityId = university.Id, ProgrammeDescription = "Fictional programme" };
        db.ApplicationRecords.Add(record); await db.SaveChangesAsync();
        var controller = Applications(db, "student-a");
        Require(await controller.SetStatus(record.Id, ReportedApplicationStatus.Planning, (ReportedApplicationStatus)999, record.UpdatedAtUtc) is BadRequestResult, "Invalid status was accepted.");
        await controller.SetStatus(record.Id, ReportedApplicationStatus.Planning, ReportedApplicationStatus.Submitted, record.UpdatedAtUtc);
        await controller.SetStatus(record.Id, ReportedApplicationStatus.Planning, ReportedApplicationStatus.Withdrawn, record.UpdatedAtUtc);
        Require((await db.ApplicationRecords.AsNoTracking().SingleAsync()).Status == ReportedApplicationStatus.Submitted, "A stale status change overwrote a newer update.");
    }
}
static async Task PlanningMaintenance()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var item = new PlanningEntry { UserId = "student-a", Title = "Fictional reminder", Category = PlanningCategory.Application };
        db.PlanningEntries.Add(item); await db.SaveChangesAsync();
        var owner = Planning(db, "student-a");
        Require(await owner.Delete(item.Id, item.UpdatedAtUtc, false) is BadRequestResult, "Reminder deletion did not require confirmation.");
        Require(await Planning(db, "student-b").Delete(item.Id, item.UpdatedAtUtc, true) is NotFoundResult, "Another user could delete a reminder.");
        Require(await owner.SetStatus(item.Id, PlanningStatus.InProgress, item.UpdatedAtUtc) is RedirectToActionResult, "Owner could not set status.");
        await owner.SetStatus(item.Id, PlanningStatus.Complete, item.UpdatedAtUtc);
        await owner.Delete(item.Id, item.UpdatedAtUtc, true);
        var current = await db.PlanningEntries.AsNoTracking().SingleAsync();
        Require(current.Status == PlanningStatus.InProgress, "Stale status or delete changed reminder.");
        Require(await owner.Delete(item.Id, current.UpdatedAtUtc, true) is RedirectToActionResult, "Owner could not delete current reminder.");
        Require(!await db.PlanningEntries.AsNoTracking().AnyAsync(), "Confirmed reminder deletion failed.");
    }
}
static async Task ApplicationMaintenance()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        var item = new ApplicationRecord { UserId = "student-a", UniversityId = university.Id, ProgrammeDescription = "Fictional programme" };
        db.ApplicationRecords.Add(item); await db.SaveChangesAsync();
        var owner = Applications(db, "student-a");
        Require(await owner.Delete(item.Id, item.UpdatedAtUtc, false) is BadRequestResult, "Application deletion did not require confirmation.");
        Require(await Applications(db, "student-b").UpdateDescription(item.Id, "Other", item.UpdatedAtUtc) is NotFoundResult, "Another user could edit a record.");
        Require(await Applications(db, "student-b").Delete(item.Id, item.UpdatedAtUtc, true) is NotFoundResult, "Another user could delete a record.");
        Require(await owner.UpdateDescription(item.Id, "Updated fictional programme", item.UpdatedAtUtc) is RedirectToActionResult, "Owner could not edit a record.");
        await owner.SetStatus(item.Id, ReportedApplicationStatus.Planning, ReportedApplicationStatus.Submitted, item.UpdatedAtUtc);
        await owner.Delete(item.Id, item.UpdatedAtUtc, true);
        var current = await db.ApplicationRecords.AsNoTracking().SingleAsync();
        Require(current.ProgrammeDescription == "Updated fictional programme" && current.Status == ReportedApplicationStatus.Planning, "Stale action overwrote or deleted the record.");
        Require(await owner.Delete(item.Id, current.UpdatedAtUtc, true) is RedirectToActionResult, "Owner could not delete current record.");
        Require(!await db.ApplicationRecords.AsNoTracking().AnyAsync(), "Confirmed application deletion failed.");
    }
}
static AlumniController Alumni(ApplicationDbContext db, string id, string role)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
    return new AlumniController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static async Task AlumniDirectoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Roles.Add(new IdentityRole { Id = "directory-alumni-role", Name = AppRoles.Alumni, NormalizedName = "ALUMNI" });
        for (var i = 0; i < 105; i++)
        {
            var id = $"alumni-{i:D3}";
            db.Users.Add(new ApplicationUser { Id = id, UserName = id + "@example.invalid", EmailConfirmed = true });
            db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = "directory-alumni-role" });
            db.AlumniProfiles.Add(new AlumniProfile { UserId = id, DisplayName = "Fictional matching alumni", IsDiscoverable = true });
        }
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Hidden matching alumni", IsDiscoverable = false });
        await db.SaveChangesAsync();
        var controller = Alumni(db, "student-a", AppRoles.Student);
        var first = (await controller.Index("matching", 999) as ViewResult)?.Model as AlumniDirectoryPage;
        Require(first is not null && first.Profiles.Count == 100 && first.NextAfterProfileId is not null && first.BeforeId == 999 && first.Profiles.All(x => x.IsDiscoverable), "First alumni page was incorrect.");
        var next = (await controller.Index("matching", 999, first!.NextAfterProfileId) as ViewResult)?.Model as AlumniDirectoryPage;
        Require(next is not null && next.Profiles.Count == 5 && next.NextAfterProfileId is null && next.BeforeId == 999 && next.Query == "matching" && next.Profiles.All(x => !first.Profiles.Any(y => y.UserId == x.UserId)), "Later alumni page was inaccessible or duplicated.");
        var hidden = (await controller.Index("Hidden") as ViewResult)?.Model as AlumniDirectoryPage;
        Require(hidden is not null && hidden.Profiles.Count == 0, "Hidden alumni profile appeared in search.");
        var target = next!.Profiles[0].UserId;
        await db.UserRoles.Where(x => x.UserId == target && x.RoleId == "directory-alumni-role").ExecuteDeleteAsync();
        var refreshed = (await controller.Index("matching", 999, first.NextAfterProfileId) as ViewResult)?.Model as AlumniDirectoryPage;
        Require(refreshed is not null && refreshed.Profiles.Count == 4 && refreshed.Profiles.All(x => x.UserId != target), "Removed alumni role remained visible.");
        Require(await controller.RequestConnection(target) is NotFoundResult, "Removed alumni role accepted a connection.");
        Require(await controller.Index(null, null, " ") is BadRequestResult && await controller.Index(null, null, new string('x', 451)) is BadRequestResult, "Invalid profile cursor was accepted.");
    }
}
static async Task AlumniConnectionPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni" }); await db.SaveChangesAsync();
        var active = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Accepted };
        db.ConnectRequests.Add(active); await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.ConnectRequests.Add(new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Cancelled });
        db.ConnectRequests.Add(new ConnectRequest { StudentUserId = "student-c", AlumniUserId = "student-b", Status = ConnectStatus.Cancelled });
        await db.SaveChangesAsync();
        var student = Alumni(db, "student-a", AppRoles.Student);
        var first = (await student.Index("test") as ViewResult)?.Model as AlumniDirectoryPage;
        Require(first is not null && first.MyRequests.Count == 100 && first.NextBeforeId.HasValue && first.Query == "test" && first.MyRequests.All(x => x.StudentUserId == "student-a"), "Student connection page was incorrect or leaked records.");
        var cursor = first!.NextBeforeId!.Value;
        db.ConnectRequests.Add(new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Cancelled }); await db.SaveChangesAsync();
        var older = (await student.Index("test", cursor) as ViewResult)?.Model as AlumniDirectoryPage;
        Require(older is not null && older.MyRequests.Count == 6 && older.Query == "test" && !older.NextBeforeId.HasValue && older.MyRequests.Any(x => x.Id == active.Id) && older.MyRequests.All(x => x.StudentUserId == "student-a" && x.Id < cursor), "Older student connection page was incorrect.");
        var alumni = Alumni(db, "student-b", AppRoles.Alumni);
        var inbox = (await alumni.Inbox() as ViewResult)?.Model as AlumniInboxPage;
        Require(inbox is not null && inbox.Requests.Count == 100 && inbox.NextBeforeId.HasValue && inbox.Requests.All(x => x.AlumniUserId == "student-b"), "Alumni inbox was incorrect.");
        var olderInbox = (await alumni.Inbox(inbox!.NextBeforeId) as ViewResult)?.Model as AlumniInboxPage;
        Require(olderInbox is not null && olderInbox.Requests.Count == 8 && olderInbox.Requests.Any(x => x.Id == active.Id), "Older alumni inbox was incorrect.");
        Require(await student.Index(null, 0) is BadRequestResult && await alumni.Inbox(0) is BadRequestResult, "Invalid connection cursor was accepted.");
        Require(await Alumni(db, "student-c", AppRoles.Student).Disconnect(active.Id) is NotFoundResult, "Outsider disconnected a connection.");
        Require(await student.Disconnect(active.Id) is RedirectToActionResult && (await db.ConnectRequests.AsNoTracking().SingleAsync(x => x.Id == active.Id)).Status == ConnectStatus.Cancelled, "Student could not disconnect older connection.");
        Require(typeof(AlumniController).GetCustomAttributes(typeof(ResponseCacheAttribute), true).OfType<ResponseCacheAttribute>().Any(a => a.NoStore), "Alumni pages lack a no-store declaration.");
    }
}
static async Task AlumniConnectionState()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "fictional-alumni-role", Name = AppRoles.Alumni, NormalizedName = "ALUMNI" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "fictional-alumni-role" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = true });
        await db.SaveChangesAsync();
        Require(await Alumni(db, "student-a", AppRoles.Student).RequestConnection("student-b") is RedirectToActionResult, "Request did not redirect.");
        Require(await Alumni(db, "student-a", AppRoles.Student).RequestConnection("student-b") is RedirectToActionResult && await db.ConnectRequests.CountAsync() == 1, "Duplicate connection was not handled.");
        var requestId = await db.ConnectRequests.Select(x => x.Id).SingleAsync();
        Require(await Alumni(db, "student-a", AppRoles.Alumni).Respond(requestId, ConnectStatus.Accepted) is NotFoundResult, "Non-owner could respond.");
        Require(await Alumni(db, "student-b", AppRoles.Alumni).Respond(requestId, ConnectStatus.Cancelled) is BadRequestResult, "Invalid response was accepted.");
        Require(await Alumni(db, "student-b", AppRoles.Alumni).Respond(requestId, ConnectStatus.Accepted) is RedirectToActionResult, "Owner could not accept.");
        Require(await Alumni(db, "student-a", AppRoles.Student).Cancel(requestId) is NotFoundResult, "An accepted request was cancelled as pending.");
        Require((await db.ConnectRequests.AsNoTracking().SingleAsync()).Status == ConnectStatus.Accepted, "Accepted status was not preserved.");
        Require(await db.UserNotifications.CountAsync(x => x.RecipientUserId == "student-b" && x.Target == NotificationTarget.AlumniConnections) == 1, "Alumni notice missing.");
        Require(await db.UserNotifications.CountAsync(x => x.RecipientUserId == "student-a" && x.Target == NotificationTarget.StudentConnections) == 1, "Student response notice missing.");
    }
}
static async Task HiddenAlumniAreNotDiscoverable()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional hidden profile", IsDiscoverable = false });
        await db.SaveChangesAsync();
        var result = await Alumni(db, "student-a", AppRoles.Student).Index(null) as ViewResult;
        Require(result?.Model is AlumniDirectoryPage page && page.Profiles.Count == 0, "Hidden alumni appeared in directory.");
        Require(await Alumni(db, "student-a", AppRoles.Student).RequestConnection("student-b") is NotFoundResult, "A hidden profile accepted a new request.");
    }
}
static async Task AdminGrantIsAudited()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
    await connection.OpenAsync();
    var services = new ServiceCollection(); services.AddLogging(); services.AddDataProtection();
    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
    services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
    await using var provider = services.BuildServiceProvider();
    using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await db.Database.EnsureCreatedAsync();
    Require((await roles.CreateAsync(new IdentityRole(AppRoles.Tutor))).Succeeded, "Role creation failed.");
    var target = new ApplicationUser { UserName = "fictional-target@example.invalid", Email = "fictional-target@example.invalid" };
    Require((await users.CreateAsync(target, "LongSynthetic1!Password")).Succeeded, "Target creation failed.");
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "synthetic-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test")) };
    var controller = new AdminController(db, users, roles) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
    Require(await controller.GrantRole(new RoleGrantInput { UserId = target.Id, Role = AppRoles.Admin, Confirm = true }) is BadRequestResult, "Admin elevation was accepted.");
    Require(await controller.GrantRole(new RoleGrantInput { UserId = target.Id, Role = AppRoles.Tutor }) is BadRequestResult && !await db.AdminAuditEntries.AnyAsync(), "Unconfirmed role grant was accepted or audited.");
    Require(await controller.GrantRole(new RoleGrantInput { UserId = target.Id, Role = AppRoles.Tutor, Confirm = true }) is RedirectToActionResult && !await users.IsInRoleAsync(target, AppRoles.Tutor) && !await db.AdminAuditEntries.AnyAsync(), "Unconfirmed account received a role or audit.");
    Require((await users.ConfirmEmailAsync(target, await users.GenerateEmailConfirmationTokenAsync(target))).Succeeded, "Synthetic confirmation failed.");
    var previousStamp = await users.GetSecurityStampAsync(target);
    Require(await controller.GrantRole(new RoleGrantInput { UserId = target.Id, Role = AppRoles.Tutor, Confirm = true }) is RedirectToActionResult, "Grant failed.");
    Require(await users.IsInRoleAsync(target, AppRoles.Tutor), "Tutor role was not assigned.");
    var currentStamp = await users.GetSecurityStampAsync(target);
    Require(currentStamp != previousStamp, "Grant did not rotate the security stamp.");
    Require(await controller.GrantRole(new RoleGrantInput { UserId = target.Id, Role = AppRoles.Tutor, Confirm = true }) is RedirectToActionResult && await users.GetSecurityStampAsync(target) == currentStamp, "Duplicate grant rotated stamp.");
    Require(await db.AdminAuditEntries.CountAsync(x => x.ActorUserId == "synthetic-admin" && x.TargetUserId == target.Id && x.Action == "Grant:Tutor") == 1, "Grant audit was not written exactly once.");
}
static async Task AdminRoleRemoval()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True"); await connection.OpenAsync();
    var services = new ServiceCollection(); services.AddLogging(); services.AddDataProtection();
    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
    services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
    await using var provider = services.BuildServiceProvider(); using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await db.Database.EnsureCreatedAsync();
    Require((await roles.CreateAsync(new IdentityRole(AppRoles.Tutor))).Succeeded && (await roles.CreateAsync(new IdentityRole(AppRoles.Alumni))).Succeeded, "Role setup failed.");
    var target = new ApplicationUser { UserName = "fictional-role-target@example.invalid", Email = "fictional-role-target@example.invalid" };
    var student = new ApplicationUser { UserName = "fictional-role-student@example.invalid", Email = "fictional-role-student@example.invalid" };
    Require((await users.CreateAsync(target, "SyntheticPassword1!")).Succeeded && (await users.CreateAsync(student, "SyntheticPassword1!")).Succeeded, "Synthetic user setup failed.");
    Require((await users.AddToRoleAsync(target, AppRoles.Tutor)).Succeeded && (await users.AddToRoleAsync(target, AppRoles.Alumni)).Succeeded, "Synthetic role setup failed.");
    db.TutorProfiles.Add(new TutorProfile { UserId = target.Id, DisplayName = "Fictional tutor", IsDiscoverable = true });
    db.AlumniProfiles.Add(new AlumniProfile { UserId = target.Id, DisplayName = "Fictional alumni", IsDiscoverable = true, IsVerifiedByAdmin = true });
    await db.SaveChangesAsync();
    db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = target.Id, ActorUserId = "fictional-admin", HourlyRateBdt = 500 });
    var booking = new BookingRequest { StudentUserId = student.Id, TutorUserId = target.Id, DurationMinutes = 60, StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600 };
    var link = new ConnectRequest { StudentUserId = student.Id, AlumniUserId = target.Id, Status = ConnectStatus.Accepted };
    db.BookingRequests.Add(booking); db.ConnectRequests.Add(link);
    var draft = new SopDraft { UserId = student.Id, Title = "Fictional draft", Body = "Synthetic text" };
    db.SopDrafts.Add(draft); await db.SaveChangesAsync();
    var review = new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = target.Id, Status = SopReviewStatus.Completed };
    db.SopReviewRequests.Add(review); await db.SaveChangesAsync();
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "fictional-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test")) };
    var admin = new AdminController(db, users, roles) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
    Require(await admin.RemoveRole(target.Id, AppRoles.Tutor, false) is BadRequestResult, "Role removal lacked confirmation.");
    Require(await admin.RemoveRole(target.Id, AppRoles.Admin, true) is BadRequestResult, "Admin role removal was allowed.");
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, target.Id), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test"));
    Require(await admin.RemoveRole(target.Id, AppRoles.Tutor, true) is ForbidResult, "Self-removal was allowed.");
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "fictional-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test"));
    var stampBefore = await users.GetSecurityStampAsync(target);
    await admin.RemoveRole(target.Id, AppRoles.Tutor, true);
    await admin.RemoveRole(target.Id, AppRoles.Alumni, true);
    Require(await users.IsInRoleAsync(target, AppRoles.Tutor) && await users.IsInRoleAsync(target, AppRoles.Alumni), "Active commitments did not block role removal.");
    await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled));
    await db.ConnectRequests.Where(x => x.Id == link.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConnectStatus.Cancelled));
    await admin.RemoveRole(target.Id, AppRoles.Tutor, true);
    Require(await users.IsInRoleAsync(target, AppRoles.Tutor), "A completed but unrevoked SOP review did not block removal.");
    await db.SopReviewRequests.Where(x => x.Id == review.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SopReviewStatus.Revoked));
    Require(await admin.RemoveRole(target.Id, AppRoles.Tutor, true) is RedirectToActionResult, "Tutor role removal did not redirect.");
    Require(!await users.IsInRoleAsync(target, AppRoles.Tutor) && await users.GetSecurityStampAsync(target) != stampBefore, "Tutor role or stamp was not changed.");
    Require(!(await db.TutorProfiles.AsNoTracking().SingleAsync()).IsDiscoverable, "Tutor profile remained discoverable.");
    Require((await db.TutorRateDecisions.AsNoTracking().OrderByDescending(x => x.Id).FirstAsync()).HourlyRateBdt is null, "Approved rate was not revoked.");
    Require(await admin.RemoveRole(target.Id, AppRoles.Alumni, true) is RedirectToActionResult && !await users.IsInRoleAsync(target, AppRoles.Alumni), "Alumni role removal failed.");
    var profile = await db.AlumniProfiles.AsNoTracking().SingleAsync();
    Require(!profile.IsDiscoverable && !profile.IsVerifiedByAdmin, "Alumni profile remained discoverable or verified.");
    Require(await db.AdminAuditEntries.CountAsync(x => x.TargetUserId == target.Id && (x.Action == "Remove:Tutor" || x.Action == "Remove:Alumni" || x.Action == "TutorRateRevoked")) == 3, "Role-removal audit was incomplete.");
}
static async Task TutorRateApproval()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
    await connection.OpenAsync();
    var services = new ServiceCollection(); services.AddLogging(); services.AddDataProtection();
    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
    services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
    await using var provider = services.BuildServiceProvider(); using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await db.Database.EnsureCreatedAsync();
    Require((await roles.CreateAsync(new IdentityRole(AppRoles.Tutor))).Succeeded, "Tutor role setup failed.");
    var tutor = new ApplicationUser { UserName = "fictional-rate@example.invalid", Email = "fictional-rate@example.invalid" };
    Require((await users.CreateAsync(tutor, "SyntheticPassword1!")).Succeeded, "Synthetic account creation failed.");
    db.TutorProfiles.Add(new TutorProfile { UserId = tutor.Id, DisplayName = "Fictional tutor", HourlyRateBdt = 123 });
    await db.SaveChangesAsync();
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "synthetic-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test")) };
    var controller = new AdminController(db, users, roles) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
    Require(await controller.SetTutorRate(tutor.Id, 0, true, 500, false) is BadRequestResult, "Approval lacked confirmation.");
    Require(await controller.SetTutorRate(tutor.Id, 0, true, 0, true) is BadRequestResult, "Zero rate was accepted.");
    await controller.SetTutorRate(tutor.Id, 0, true, 500, true);
    Require(await db.TutorRateDecisions.CountAsync() == 0, "An unconfirmed account without Tutor role got an approved rate.");
    Require((await users.ConfirmEmailAsync(tutor, await users.GenerateEmailConfirmationTokenAsync(tutor))).Succeeded, "Synthetic confirmation failed.");
    Require((await users.AddToRoleAsync(tutor, AppRoles.Tutor)).Succeeded, "Tutor role grant failed.");
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, tutor.Id), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test"));
    Require(await controller.SetTutorRate(tutor.Id, 0, true, 500, true) is ForbidResult, "Self approval was allowed.");
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "synthetic-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test"));
    await controller.SetTutorRate(tutor.Id, 0, true, 500, true);
    var first = await db.TutorRateDecisions.AsNoTracking().SingleAsync();
    Require(first.HourlyRateBdt == 500 && first.ActorUserId == "synthetic-admin", "Approval was not recorded.");
    Require((await db.TutorProfiles.AsNoTracking().SingleAsync()).HourlyRateBdt == 123, "Self-reported rate was overwritten.");
    await controller.SetTutorRate(tutor.Id, 0, true, 600, true);
    Require(await db.TutorRateDecisions.CountAsync() == 1, "Stale approval changed the rate.");
    await controller.SetTutorRate(tutor.Id, first.Id, false, null, true);
    var decisions = await db.TutorRateDecisions.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    Require(decisions.Count == 2 && decisions[1].HourlyRateBdt == null, "Revocation was not recorded.");
    Require(await db.AdminAuditEntries.CountAsync(x => x.TargetUserId == tutor.Id && (x.Action == "TutorRateApproved" || x.Action == "TutorRateRevoked")) == 2, "Rate decisions were not audited.");
}
static async Task SandboxQuotesAreScoped()
{
    Require(SandboxQuoteCalculator.TotalPaisa(1, 1) == 2, "Fractional paisa was not rounded half up.");
    Require(SandboxQuoteCalculator.TotalPaisa(3, 1) == 5, "Exact paisa calculation is wrong.");
    Require(SandboxQuoteCalculator.TotalPaisa(1_000_000, 1440) == 2_400_000_000L, "Large amount overflowed or was miscalculated.");
    var invalidRejected = false;
    try { SandboxQuoteCalculator.TotalPaisa(0, 60); } catch (ArgumentOutOfRangeException) { invalidRejected = true; }
    Require(invalidRejected, "Invalid rate was accepted by calculator.");
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var tutor = await db.Users.SingleAsync(x => x.Id == "student-b"); tutor.EmailConfirmed = true;
        db.TutorProfiles.Add(new TutorProfile { UserId = tutor.Id, DisplayName = "Fictional tutor", HourlyRateBdt = 999 });
        db.Roles.Add(new IdentityRole { Id = "fictional-tutor-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = tutor.Id, RoleId = "fictional-tutor-role" });
        await db.SaveChangesAsync();
        var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = tutor.Id, Status = BookingStatus.Accepted, StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200, DurationMinutes = 30 };
        db.BookingRequests.Add(booking); await db.SaveChangesAsync();
        var owner = Bookings(db, "student-a", AppRoles.Student);
        Require(await Bookings(db, "student-b", AppRoles.Student).SandboxQuote(booking.Id) is NotFoundResult, "Another user accessed the estimate.");
        var absent = (await owner.SandboxQuote(booking.Id) as ViewResult)?.Model as SandboxQuotePage;
        Require(absent is not null && absent.TotalPaisa is null, "Self-reported rate was treated as approved.");
        db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = 500 });
        await db.SaveChangesAsync();
        var quote = (await owner.SandboxQuote(booking.Id) as ViewResult)?.Model as SandboxQuotePage;
        Require(quote is not null && quote.HourlyRateBdt == 500 && quote.TotalPaisa == 25000, "Approved rate or duration calculation was not used.");
        db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = null });
        await db.SaveChangesAsync();
        var revoked = (await owner.SandboxQuote(booking.Id) as ViewResult)?.Model as SandboxQuotePage;
        Require(revoked is not null && revoked.TotalPaisa is null, "Revoked rate was used.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Pending));
        Require(await owner.SandboxQuote(booking.Id) is NotFoundResult, "A pending booking received an estimate.");
    }
}
static Task FictionalLanguageQuizIsGraded()
{
    static FictionalLanguageQuizController AsStudent()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        return new FictionalLanguageQuizController { ControllerContext = new ControllerContext { HttpContext = context } };
    }
    var controller = AsStudent();
    Require(controller.Index() is ViewResult { Model: FictionalQuizPage { Feedback: null } page } && page.Questions.Count == 5, "Language questions were not presented.");
    var incomplete = controller.Check(new Dictionary<int, string> { [1] = "A" }) as ViewResult;
    Require(incomplete?.Model is FictionalQuizPage { Feedback: null } && !controller.ModelState.IsValid, "Incomplete language answers were accepted.");
    var valid = AsStudent();
    var answers = new Dictionary<int, string> { [1] = "A", [2] = "B", [3] = "C", [4] = "A", [5] = "B" };
    var result = valid.Check(answers) as ViewResult;
    Require(result?.Model is FictionalQuizPage { CorrectCount: 5 } graded && graded.Feedback?.Count == 5, "Language grading was incorrect.");
    answers[5] = "invalid";
    Require(!FictionalLanguageQuiz.AreValid(answers), "Invalid answer was accepted.");
    Require(Attribute.IsDefined(typeof(FictionalLanguageQuizController).GetMethod("Check")!, typeof(ValidateAntiForgeryTokenAttribute)), "Language quiz antiforgery declaration missing.");
    return Task.CompletedTask;
}
static Task FictionalQuizIsGraded()
{
    static FictionalQuizController AsStudent()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "fictional-student"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        return new FictionalQuizController { ControllerContext = new ControllerContext { HttpContext = context } };
    }
    var page = AsStudent().Index() as ViewResult;
    Require(page?.Model is FictionalQuizPage q && q.Questions.Count == 5 && q.Feedback is null, "Quiz questions were not presented without results.");
    Require(typeof(FictionalQuizQuestion).GetProperty("Correct") is null, "The question view model exposes an answer property.");
    var invalid = AsStudent();
    var missing = invalid.Check(new Dictionary<int, string> { [1] = "B" }) as ViewResult;
    Require(missing?.Model is FictionalQuizPage incomplete && incomplete.Feedback is null && !invalid.ModelState.IsValid, "Incomplete answers were graded.");
    var unknown = AsStudent();
    Require(unknown.Check(new Dictionary<int, string> { [1] = "Z", [2] = "B", [3] = "A", [4] = "B", [5] = "B" }) is ViewResult && !unknown.ModelState.IsValid, "Invalid option was accepted.");
    var answers = new Dictionary<int, string> { [1] = "B", [2] = "B", [3] = "A", [4] = "B", [5] = "A" };
    var result = AsStudent().Check(answers) as ViewResult;
    Require(result?.Model is FictionalQuizPage graded && graded.CorrectCount == 4 && graded.Feedback?.Count == 5 && !graded.Feedback[4].IsCorrect, "Quiz grading was incorrect.");
    Require(typeof(FictionalQuizController).GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Quiz has no Student role requirement.");
    Require(Attribute.IsDefined(typeof(FictionalQuizController).GetMethod("Check")!, typeof(ValidateAntiForgeryTokenAttribute)), "Quiz POST has no antiforgery attribute.");
    return Task.CompletedTask;
}
static async Task SandboxPriceSnapshotsAreScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var tutor = await db.Users.SingleAsync(x => x.Id == "student-b"); tutor.EmailConfirmed = true;
        (await db.Users.SingleAsync(x => x.Id == "student-a")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "snapshot-student-role", Name = AppRoles.Student, NormalizedName = "STUDENT" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-a", RoleId = "snapshot-student-role" });
        db.TutorProfiles.Add(new TutorProfile { UserId = tutor.Id, DisplayName = "Fictional tutor", HourlyRateBdt = 999 });
        db.Roles.Add(new IdentityRole { Id = "snapshot-tutor-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = tutor.Id, RoleId = "snapshot-tutor-role" });
        await db.SaveChangesAsync();
        var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = tutor.Id, Status = BookingStatus.Accepted, StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200, DurationMinutes = 30 };
        var rate = new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = 500 };
        db.BookingRequests.Add(booking); db.TutorRateDecisions.Add(rate); await db.SaveChangesAsync();
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-b", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1) is null, "A different user captured a snapshot.");
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 31, 1) is null, "Stale booking duration was accepted.");
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "snapshot-student-role").ExecuteDeleteAsync();
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1) is null, "Student without role captured a snapshot.");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES ('student-a', 'snapshot-student-role')");
        var key = await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1);
        Require(key is not null, "Current owned booking could not be captured.");
        var snapshot = await db.SandboxPriceSnapshots.AsNoTracking().SingleAsync();
        Require(snapshot.SnapshotKey == key && snapshot.StudentUserId == "student-a" && snapshot.TutorRateDecisionId == rate.Id && snapshot.HourlyRateBdt == 500 && snapshot.AmountPaisa == 25000 && snapshot.BookingVersion == 1, "Snapshot did not use current server-owned values.");
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-b", key) is null, "Another user prepared an intent.");
        var firstIntent = await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key);
        var replay = await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key);
        Require(firstIntent is not null && replay is not null && firstIntent.Id == replay.Id && firstIntent.TransactionId == replay.TransactionId, "Same snapshot did not return the same intent.");
        Require(!await SandboxDispatchClaimService.TryClaimAsync(db, "student-b", firstIntent!.Id), "Another user claimed dispatch.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, 2));
        Require(!await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id), "Stale booking version claimed dispatch.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, 1));
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var rejectedTransaction = false;
            try { await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id); }
            catch (InvalidOperationException) { rejectedTransaction = true; }
            Require(rejectedTransaction, "Dispatch claim accepted caller transaction.");
            await tx.RollbackAsync();
        }
        using (var ambient = new System.Transactions.TransactionScope(System.Transactions.TransactionScopeAsyncFlowOption.Enabled))
        {
            var rejectedAmbient = false;
            try { await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id); }
            catch (InvalidOperationException) { rejectedAmbient = true; }
            Require(rejectedAmbient, "Dispatch claim accepted an ambient transaction.");
        }
        // Simulate a transaction started directly on the SQLite connection, outside EF tracking.
        await db.Database.ExecuteSqlRawAsync("BEGIN IMMEDIATE");
        var rejectedRaw = false;
        try { await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id); }
        catch (SqliteException) { rejectedRaw = true; }
        catch (InvalidOperationException) { rejectedRaw = true; }
        finally { await db.Database.ExecuteSqlRawAsync("ROLLBACK"); }
        Require(rejectedRaw && !(await db.SandboxPaymentIntents.AsNoTracking().SingleAsync()).DispatchClaimedAtUtc.HasValue, "Dispatch claim accepted an untracked SQLite transaction.");
        Require(await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id), "Current intent was not claimed.");
        Require(!await SandboxDispatchClaimService.TryClaimAsync(db, "student-a", firstIntent.Id), "Dispatch claim was repeated.");
        Require((await db.SandboxPaymentIntents.AsNoTracking().SingleAsync()).DispatchClaimedAtUtc.HasValue, "Claim was not persisted.");
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Unconfirmed student replayed an intent.");
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        var anotherKey = await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1);
        Require(anotherKey is not null && await SandboxPaymentIntentService.PrepareAsync(db, "student-a", anotherKey) is null, "A different snapshot created a second intent for one booking.");
        Require(await db.SandboxPaymentIntents.CountAsync() == 1, "Duplicate intents were persisted.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled));
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Cancelled booking returned a stale intent.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Accepted).SetProperty(x => x.DurationMinutes, 45));
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Rescheduled booking returned a stale intent.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.DurationMinutes, 30));
        await db.Users.Where(x => x.Id == tutor.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Unconfirmed tutor returned an intent.");
        await db.Users.Where(x => x.Id == tutor.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        await db.UserRoles.Where(x => x.UserId == tutor.Id && x.RoleId == "snapshot-tutor-role").ExecuteDeleteAsync();
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Removed tutor role returned an intent.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [AspNetUserRoles] ([UserId], [RoleId]) VALUES ({tutor.Id}, {"snapshot-tutor-role"})");
        Require((await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key))?.Id == firstIntent!.Id, "Current replay did not retain the intent.");
        string Payload(string val, string amount = "250.00", string status = "VALID", string risk = "0") =>
            $"{{\"status\":\"{status}\",\"tran_id\":\"{firstIntent!.TransactionId}\",\"val_id\":\"{val}\",\"currency_type\":\"BDT\",\"currency_amount\":\"{amount}\",\"risk_level\":\"{risk}\"}}";
        var handler = new SyntheticValidationHandler { Body = Payload("FICTIONAL-VAL", amount: "251.00") };
        using var validator = new SandboxOrderValidator(handler);
        async Task<SandboxEvidenceResult> Record(string val) => await SandboxEvidenceRecorder.RecordAsync(db, validator, "synthetic-store", "synthetic-secret", firstIntent!.TransactionId, val);
        static FormCollection Callback(params (string Key, Microsoft.Extensions.Primitives.StringValues Value)[] entries) =>
            new(entries.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal));
        async Task<SandboxEvidenceResult> Process(IFormCollection? form) =>
            await SandboxCallbackProcessor.ProcessAsync(db, validator, form, "synthetic-store", "synthetic-secret");
        Require(await Process(null) == SandboxEvidenceResult.Rejected && handler.Calls == 0, "Missing callback caused validation.");
        Require(await Process(Callback(("tran_id", new Microsoft.Extensions.Primitives.StringValues(new[] { "FIRST", "SECOND" })), ("val_id", "FICTIONAL-VAL"))) == SandboxEvidenceResult.Rejected && handler.Calls == 0, "Repeated callback identifier caused validation.");
        Require(await Process(Callback(("tran_id", "UNKNOWN-TXN"), ("val_id", "FICTIONAL-VAL"))) == SandboxEvidenceResult.Rejected && handler.Calls == 0, "Unknown transaction caused validation.");
        var spoofed = Callback(("tran_id", firstIntent!.TransactionId), ("val_id", "FICTIONAL-VAL"), ("status", "VALID"), ("amount", "250.00"));
        Require(await Process(spoofed) == SandboxEvidenceResult.Rejected && !await db.SandboxValidationEvidence.AnyAsync(), "Callback fields overrode mismatched provider amount.");
        Require(await Record("FICTIONAL-VAL") == SandboxEvidenceResult.Rejected && !await db.SandboxValidationEvidence.AnyAsync(), "Incorrect amount created evidence.");
        handler.Body = Payload("FICTIONAL-VAL", risk: "1");
        Require(await Process(spoofed) == SandboxEvidenceResult.NeedsReview && !await db.SandboxValidationEvidence.AnyAsync(), "Risky response created evidence.");
        handler.StatusCode = System.Net.HttpStatusCode.ServiceUnavailable;
        Require(await Process(spoofed) == SandboxEvidenceResult.Unavailable && !await db.SandboxValidationEvidence.AnyAsync(), "Unavailable validation created evidence.");
        handler.StatusCode = System.Net.HttpStatusCode.OK;
        handler.Body = Payload("FICTIONAL-VAL");
        handler.BeforeResponse = async () => { await db.SandboxPriceSnapshots.Where(x => x.Id == snapshot.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.AmountPaisa, 25100L)); };
        Require(await Record("FICTIONAL-VAL") == SandboxEvidenceResult.Rejected && !await db.SandboxValidationEvidence.AnyAsync(), "Changed snapshot produced evidence.");
        handler.BeforeResponse = null;
        await db.SandboxPriceSnapshots.Where(x => x.Id == snapshot.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.AmountPaisa, 25000L));
        handler.BeforeResponse = async () => { await db.SandboxPriceSnapshots.Where(x => x.Id == snapshot.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.HourlyRateBdt, 501)); };
        Require(await Record("FICTIONAL-VAL") == SandboxEvidenceResult.Rejected && !await db.SandboxValidationEvidence.AnyAsync(), "Changed snapshot rate produced evidence.");
        handler.BeforeResponse = null;
        await db.SandboxPriceSnapshots.Where(x => x.Id == snapshot.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.HourlyRateBdt, 500));
        Require(await Process(spoofed) == SandboxEvidenceResult.RecordedForReview && await db.SandboxValidationEvidence.CountAsync() == 1, "Matching synthetic evidence was not recorded for review.");
        handler.Body = Payload("FICTIONAL-VAL", status: "VALIDATED");
        Require(await Record("FICTIONAL-VAL") == SandboxEvidenceResult.Duplicate, "Duplicate evidence was not idempotent.");
        var conflictingCallbackFields = Callback(("tran_id", firstIntent!.TransactionId), ("val_id", "FICTIONAL-VAL"), ("status", "FAILED"), ("amount", "0.01"));
        Require(await Process(conflictingCallbackFields) == SandboxEvidenceResult.Duplicate && await db.SandboxValidationEvidence.CountAsync() == 1, "Callback fields changed provider-validated evidence.");
        handler.Body = Payload("OTHER-VAL");
        Require(await Process(Callback(("tran_id", firstIntent!.TransactionId), ("val_id", "OTHER-VAL"))) == SandboxEvidenceResult.Conflict && await db.SandboxValidationEvidence.CountAsync() == 1, "Conflicting validation created evidence.");
        // Simulate a reschedule that returns to the same visible time and duration.
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, 2));
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Snapshot replay survived a booking-version change.");
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1) is null, "Stale booking version captured a snapshot.");
        // Reset only in this isolated synthetic fixture to continue independent rate checks.
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, 1));
        db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = null }); await db.SaveChangesAsync();
        Require(await SandboxPaymentIntentService.PrepareAsync(db, "student-a", key) is null, "Revoked rate returned a stale intent.");
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1) is null, "Revoked rate was captured.");
        var smallRate = new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = 1 };
        db.TutorRateDecisions.Add(smallRate); await db.SaveChangesAsync();
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, smallRate.Id, booking.StartUnixSeconds, 30, 1) is null, "Below-sandbox-minimum amount was captured.");
        var restoredRate = new TutorRateDecision { TutorUserId = tutor.Id, ActorUserId = "fictional-admin", HourlyRateBdt = 500 };
        db.TutorRateDecisions.Add(restoredRate); await db.SaveChangesAsync();
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled));
        Require(await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, restoredRate.Id, booking.StartUnixSeconds, 30, 1) is null, "Cancelled booking was captured.");
        Require(await db.SandboxPriceSnapshots.CountAsync() == 2, "Rejected requests changed stored snapshots.");
    }
}
static Task SandboxCallbackParsing()
{
    static FormCollection Form(params (string Key, Microsoft.Extensions.Primitives.StringValues Value)[] entries) =>
        new(entries.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal));
    Require(SandboxCallbackFields.TryRead(Form(("tran_id", "SYNTHETIC-TXN"), ("val_id", "SYNTHETIC-VAL"), ("status", "VALID")), out var fields) && fields?.TransactionId == "SYNTHETIC-TXN" && fields.ValidationId == "SYNTHETIC-VAL", "Synthetic callback identifiers were not read.");
    Require(!SandboxCallbackFields.TryRead(null, out _) && !SandboxCallbackFields.TryRead(Form(("tran_id", "SYNTHETIC-TXN")), out _), "Missing form or identifier was accepted.");
    Require(!SandboxCallbackFields.TryRead(Form(("tran_id", new Microsoft.Extensions.Primitives.StringValues(new[] { "FIRST", "SECOND" })), ("val_id", "VAL")), out _), "Repeated identifier was accepted.");
    Require(!SandboxCallbackFields.TryRead(Form(("tran_id", "FIRST"), ("TRAN_ID", "SECOND"), ("val_id", "VAL")), out _), "Case-variant duplicate identifier was accepted.");
    Require(!SandboxCallbackFields.TryRead(Form(("tran_id", "bad value"), ("val_id", "VAL")), out _) && !SandboxCallbackFields.TryRead(Form(("tran_id", new string('A', 31)), ("val_id", "VAL")), out _), "Unsafe identifier was accepted.");
    Require(!SandboxCallbackFields.TryRead(Form(("tran_id", "TXN"), ("val_id", "VAL"), ("extra", new string('x', 2049))), out _), "Oversized field was accepted.");
    var many = Enumerable.Range(0, 33).Select(i => ($"field{i}", new Microsoft.Extensions.Primitives.StringValues("x"))).ToArray();
    Require(!SandboxCallbackFields.TryRead(Form(many), out _), "Too many fields were accepted.");
    return Task.CompletedTask;
}
static async Task SandboxValidationIsFailClosed()
{
    const string ok = "{\"status\":\"VALID\",\"tran_id\":\"SYNTHETIC-TXN\",\"val_id\":\"SYNTHETIC-VAL\",\"currency_type\":\"BDT\",\"currency_amount\":\"12.34\",\"currency\":\"BDT\",\"amount\":\"12.34\",\"risk_level\":\"0\"}";
    var handler = new SyntheticValidationHandler { Body = ok };
    using var validator = new SandboxOrderValidator(handler);
    async Task<SandboxValidationResult> Validate() => await validator.ValidateAsync("synthetic-store", "synthetic-secret", "SYNTHETIC-VAL", "SYNTHETIC-TXN", 1234);
    Require(await Validate() == SandboxValidationResult.Matches, "Valid synthetic response did not match.");
    Require(handler.LastHost == "sandbox.sslcommerz.com" && handler.LastPath == "/validator/api/validationserverAPI.php", "Validation did not use the fixed sandbox endpoint.");
    handler.Body = ok.Replace("VALID\"", "VALIDATED\"");
    Require(await Validate() == SandboxValidationResult.Matches, "Repeated validation response was rejected.");
    handler.Body = ok.Replace("SYNTHETIC-TXN", "OTHER-TXN");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different transaction matched.");
    handler.Body = ok.Replace("SYNTHETIC-VAL", "OTHER-VAL");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different validation ID matched.");
    handler.Body = ok.Replace("12.34", "12.35");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different amount matched.");
    handler.Body = ok.Replace("BDT", "USD");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different currency matched.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":\"1\"");
    Require(await Validate() == SandboxValidationResult.Review, "Risk flag was ignored.");
    handler.Body = ok.Replace("\"status\":\"VALID\"", "\"status\":\"VALID\",\"status\":\"VALID\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Duplicate JSON field was accepted.");
    handler.Body = ok.Replace("\"status\":\"VALID\"", "\"status\":\"VALID\",\"STATUS\":\"FAILED\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Case-variant validation status was accepted.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":0").Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":12.34").Replace("\"amount\":\"12.34\"", "\"amount\":12.34");
    Require(await Validate() == SandboxValidationResult.Matches, "Matching numeric synthetic amount or low risk was rejected.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":1");
    Require(await Validate() == SandboxValidationResult.Review, "Numeric high risk was accepted.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":12.35");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different numeric amount matched.");
    handler.Body = ok.Replace("\"amount\":\"12.34\"", "\"amount\":12.35");
    Require(await Validate() == SandboxValidationResult.Rejected, "Different numeric base amount matched.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":\"12.340000000000000000000000000001\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Fractional string amount was rounded into a match.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":12.340000000000000000000000000001");
    Require(await Validate() == SandboxValidationResult.Rejected, "Fractional numeric amount was rounded into a match.");
    handler.Body = ok.Replace("\"amount\":\"12.34\"", "\"amount\":\"12.340000000000000000000000000001\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Fractional base amount was rounded into a match.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":\"12.3400\"").Replace("\"amount\":\"12.34\"", "\"amount\":12.3400");
    Require(await Validate() == SandboxValidationResult.Matches, "Equivalent trailing zero amounts did not match.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":1.234e1");
    Require(await Validate() == SandboxValidationResult.Rejected, "Unsupported exponential amount was accepted.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":\"12.\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Malformed string amount was accepted.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":\"99999999999999999999999999.99\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Out-of-range amount was accepted.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":null");
    Require(await Validate() == SandboxValidationResult.Review, "Unknown risk was accepted.");
    handler.Body = ok.Replace("\"currency_amount\":\"12.34\"", "\"currency_amount\":\"12.34\",\"CURRENCY_AMOUNT\":\"999.00\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Case-variant validation amount was accepted.");
    handler.Body = ok.Replace("\"amount\":\"12.34\"", "\"AMOUNT\":\"999.00\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Case-variant optional amount was ignored.");
    handler.Body = ok.Replace("\"currency\":\"BDT\"", "\"CURRENCY\":\"USD\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Case-variant optional currency was ignored.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":\"0\",\"STORE_ID\":\"OTHER-STORE\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Case-variant optional store was ignored.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":\"0\",\"store_id\":\"synthetic-store\"");
    Require(await Validate() == SandboxValidationResult.Matches, "Matching optional store was rejected.");
    handler.Body = ok.Replace("\"risk_level\":\"0\"", "\"risk_level\":\"0\",\"store_id\":\"OTHER-STORE\"");
    Require(await Validate() == SandboxValidationResult.Rejected, "Mismatched optional store was accepted.");
    handler.Body = "not json";
    Require(await Validate() == SandboxValidationResult.Rejected, "Malformed JSON was accepted.");
    handler.Body = new string('x', 65537);
    Require(await Validate() == SandboxValidationResult.Unavailable, "Oversized response was accepted.");
    handler.Body = ok; handler.StatusCode = System.Net.HttpStatusCode.Redirect;
    Require(await Validate() == SandboxValidationResult.Unavailable, "Redirect was accepted.");
    var calls = handler.Calls;
    Require(await validator.ValidateAsync("synthetic-store", "synthetic-secret", "../invalid", "SYNTHETIC-TXN", 1234) == SandboxValidationResult.Rejected && handler.Calls == calls, "Invalid ID caused a request.");
}
static async Task SandboxReviewIsRestricted()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        await EnableBookingActors(db);
        db.Users.Add(new ApplicationUser { Id = "fictional-admin", UserName = "admin@example.invalid", EmailConfirmed = false });
        db.Roles.Add(new IdentityRole { Id = "sandbox-admin", Name = AppRoles.Admin, NormalizedName = "ADMIN" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "fictional-admin", RoleId = "sandbox-admin" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        var rate = new TutorRateDecision { TutorUserId = "student-b", ActorUserId = "fictional-admin", HourlyRateBdt = 500 };
        db.TutorRateDecisions.Add(rate);
        var intents = new List<SandboxPaymentIntent>();
        for (var i = 0; i < 103; i++)
        {
            var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = 2000000000, DurationMinutes = 30, Status = BookingStatus.Accepted };
            var snapshot = new SandboxPriceSnapshot { Booking = booking, BookingVersion = 1, SnapshotKey = Guid.NewGuid().ToString("N"), StudentUserId = "student-a", RateDecision = rate, StartUnixSeconds = booking.StartUnixSeconds, DurationMinutes = 30, HourlyRateBdt = 500, AmountPaisa = 25000 };
            intents.Add(new SandboxPaymentIntent { Booking = booking, Snapshot = snapshot, TransactionId = $"SYNTHETIC-{i}", DispatchClaimedAtUtc = i >= 101 ? null : DateTimeOffset.UtcNow });
        }
        db.SandboxPaymentIntents.AddRange(intents);
        await db.SaveChangesAsync();
        db.SandboxValidationEvidence.AddRange(
            new SandboxValidationEvidence { SandboxPaymentIntentId = intents[0].Id, ValidationId = "SYNTHETIC-VAL" },
            new SandboxValidationEvidence { SandboxPaymentIntentId = intents[101].Id, ValidationId = "SYNTHETIC-UNCLAIMED" });
        await db.SaveChangesAsync();
        await db.BookingRequests.Where(x => x.Id == intents[0].BookingRequestId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled));
        await db.BookingRequests.Where(x => x.Id == intents[1].BookingRequestId).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, 2));
        await db.BookingRequests.Where(x => x.Id == intents[2].BookingRequestId).ExecuteUpdateAsync(s => s.SetProperty(x => x.StartUnixSeconds, 1000000000L));
        await db.SandboxPriceSnapshots.Where(x => x.Id == intents[2].SandboxPriceSnapshotId).ExecuteUpdateAsync(s => s.SetProperty(x => x.StartUnixSeconds, 1000000000L));
        static SandboxReviewController AsUser(ApplicationDbContext database, string id, string role)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
            return new SandboxReviewController(database) { ControllerContext = new ControllerContext { HttpContext = context } };
        }
        Require(await AsUser(db, "student-a", AppRoles.Student).Index() is ForbidResult, "Non-admin accessed sandbox review.");
        var admin = AsUser(db, "fictional-admin", AppRoles.Admin);
        Require(await admin.Index() is ForbidResult, "Unconfirmed admin accessed sandbox review.");
        await db.Users.Where(x => x.Id == "fictional-admin").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        Require(await admin.Index(0) is BadRequestResult, "Invalid review cursor was accepted.");
        var first = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(first is not null && first.Rows.Count == 100 && first.NextBeforeId.HasValue, "First review page was incomplete.");
        var older = (await admin.Index(first!.NextBeforeId) as ViewResult)?.Model as SandboxReviewPage;
        Require(older is not null && older.Rows.Count == 2 && older.NextBeforeId is null, "Older review page was incomplete.");
        var all = first.Rows.Concat(older!.Rows).ToList();
        Require(all.Select(x => x.IntentId).Distinct().Count() == 102 && all.All(x => x.IntentId != intents[102].Id), "Review pages duplicated or included an unclaimed intent without evidence.");
        Require(all.Any(x => x.IntentId == intents[0].Id && x.ClaimedAtUtc.HasValue && x.EvidenceRecorded && x.SnapshotDoesNotMatchBooking), "Cancelled booking or review evidence was missing.");
        Require(all.Any(x => x.IntentId == intents[1].Id && x.SnapshotDoesNotMatchBooking), "Changed booking version was not flagged.");
        Require(all.Any(x => x.IntentId == intents[2].Id && !x.SnapshotDoesNotMatchBooking && x.BookingStartPassed), "Matching but past booking was not flagged.");
        Require(all.Any(x => x.IntentId == intents[3].Id && !x.SnapshotDoesNotMatchBooking && !x.BookingStartPassed), "Matching future booking was incorrectly flagged.");
        Require(all.Any(x => x.IntentId == intents[101].Id && !x.ClaimedAtUtc.HasValue && x.EvidenceRecorded), "Evidence with no dispatch claim was hidden.");
        Require(all.All(x => !x.RateDecisionChanged), "Current synthetic rate decision was incorrectly flagged.");
        Require(all.All(x => !x.SnapshotAmountMismatch), "Consistent snapshot amount was incorrectly flagged.");
        await db.SandboxPriceSnapshots.Where(x => x.Id == intents[3].SandboxPriceSnapshotId).ExecuteUpdateAsync(s => s.SetProperty(x => x.AmountPaisa, 25100L));
        var changedAmount = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(changedAmount is not null && changedAmount.Rows.Any(x => x.IntentId == intents[3].Id && x.SnapshotAmountMismatch) &&
            changedAmount.Rows.Any(x => x.IntentId != intents[3].Id && !x.SnapshotAmountMismatch), "Snapshot amount mismatch was not isolated and flagged.");
        Require(all.All(x => !x.StudentCurrentlyIneligible && !x.TutorCurrentlyIneligible), "Confirmed synthetic actors were incorrectly flagged.");
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "booking-student").ExecuteDeleteAsync();
        await db.Users.Where(x => x.Id == "student-b").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        var ineligible = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(ineligible is not null && ineligible.Rows.All(x => x.StudentCurrentlyIneligible && x.TutorCurrentlyIneligible), "Removed student role or unconfirmed tutor was not flagged.");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES ('student-a', 'booking-student')");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "booking-tutor").ExecuteDeleteAsync();
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        await db.Users.Where(x => x.Id == "student-b").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        var otherIneligible = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(otherIneligible is not null && otherIneligible.Rows.All(x => x.StudentCurrentlyIneligible && x.TutorCurrentlyIneligible), "Unconfirmed student or removed tutor role was not flagged.");
        await db.TutorRateDecisions.Where(x => x.Id == rate.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.HourlyRateBdt, 501));
        var changedRate = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(changedRate is not null && changedRate.Rows.All(x => x.RateDecisionChanged), "Changed captured rate was not flagged.");
        await db.TutorRateDecisions.Where(x => x.Id == rate.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.HourlyRateBdt, 500));
        db.TutorRateDecisions.Add(new TutorRateDecision { TutorUserId = "student-b", ActorUserId = "fictional-admin", HourlyRateBdt = 500 });
        await db.SaveChangesAsync();
        var reapproved = (await admin.Index() as ViewResult)?.Model as SandboxReviewPage;
        Require(reapproved is not null && reapproved.Rows.All(x => x.RateDecisionChanged), "Reapproval at the same rate was not flagged.");
        await db.UserRoles.Where(x => x.UserId == "fictional-admin" && x.RoleId == "sandbox-admin").ExecuteDeleteAsync();
        Require(await admin.Index() is ForbidResult, "Removed Admin role accessed sandbox review.");
        Require(typeof(SandboxReviewController).GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Admin), "Sandbox review has no Admin requirement.");
        Require(Attribute.IsDefined(typeof(SandboxReviewController), typeof(ResponseCacheAttribute)), "Sandbox review has no no-store declaration.");
    }
}
static async Task SandboxSessionIsFailClosed()
{
    const string ok = "{\"status\":\"SUCCESS\",\"sessionkey\":\"SYNTHETICSESSION\",\"GatewayPageURL\":\"https://sandbox.sslcommerz.com/EasyCheckOut/synthetic\"}";
    var handler = new SyntheticSessionHandler { Body = ok };
    using var client = new SandboxSessionClient(handler);
    var snapshot = new SandboxPriceSnapshot { AmountPaisa = 1234 };
    var origin = new Uri("https://fictional.example.invalid/");
    async Task<SandboxSessionResult> Create() => await client.CreateAsync("synthetic-store", "synthetic-secret", origin, snapshot, "SYNTHETIC-TXN");
    var result = await Create();
    Require(result.Outcome == SandboxSessionOutcome.ReadyForSandboxRedirect && result.GatewayUrl?.Host == "sandbox.sslcommerz.com", "Synthetic sandbox session was not parsed.");
    Require(handler.Host == "sandbox.sslcommerz.com" && handler.Path == "/gwprocess/v4/api.php" && handler.Method == "POST", "Client did not use the fixed sandbox POST endpoint.");
    Require(handler.Amount == "12.34" && handler.Currency == "BDT" && handler.Callback == "https://fictional.example.invalid/SandboxPayments/Ipn", "Server amount, currency or configured callback was wrong.");
    Require(!result.ToString().Contains("synthetic", StringComparison.OrdinalIgnoreCase), "Result string exposed a gateway URL.");
    handler.Body = ok.Replace("sandbox.sslcommerz.com/EasyCheckOut/synthetic", "sandbox.sslcommerz.com.attacker.invalid/fake");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Lookalike redirect host was accepted.");
    handler.Body = ok.Replace("https://sandbox.sslcommerz.com", "http://sandbox.sslcommerz.com");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Insecure redirect was accepted.");
    handler.Body = ok.Replace("https://sandbox.sslcommerz.com", "https://user@sandbox.sslcommerz.com");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Redirect userinfo was accepted.");
    handler.Body = ok.Replace("\"status\":\"SUCCESS\"", "\"status\":\"SUCCESS\",\"status\":\"SUCCESS\"");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Duplicate JSON property was accepted.");
    handler.Body = ok.Replace("\"status\":\"SUCCESS\"", "\"status\":\"SUCCESS\",\"STATUS\":\"FAILED\"");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Case-variant session status was accepted.");
    handler.Body = ok.Replace("\"GatewayPageURL\":", "\"GATEWAYPAGEURL\":\"https://attacker.invalid\",\"GatewayPageURL\":");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Case-variant gateway URL was accepted.");
    handler.Body = ok.Replace("https://sandbox.sslcommerz.com/EasyCheckOut/synthetic", "https://sandbox.sslcommerz.com:8443/EasyCheckOut/synthetic");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Non-default redirect port was accepted.");
    handler.Body = ok.Replace("https://sandbox.sslcommerz.com/EasyCheckOut/synthetic", "https://sandbox.sslcommerz.com/EasyCheckOut/synthetic#fragment");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Redirect fragment was accepted.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/other/redirect");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Unrelated same-host path was accepted.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/EasyCheckOut/");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Empty sandbox checkout path was accepted.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/EasyCheckOut/%2fredirect");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Escaped checkout path was accepted.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/EasyCheckOut/../redirect");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Path outside checkout was accepted after normalization.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/EasyCheckOutOther/synthetic");
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Lookalike checkout path was accepted.");
    handler.Body = ok.Replace("/EasyCheckOut/synthetic", "/EasyCheckOut/synthetic?session=fictional");
    Require((await Create()).Outcome == SandboxSessionOutcome.ReadyForSandboxRedirect, "Synthetic sandbox checkout query was rejected.");
    handler.Body = "invalid json";
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Malformed response was accepted.");
    handler.Body = new string('x', 65537);
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "Oversized response was accepted.");
    handler.Body = ok; handler.StatusCode = System.Net.HttpStatusCode.Redirect;
    Require((await Create()).Outcome == SandboxSessionOutcome.Unknown, "HTTP redirect was accepted.");
    var calls = handler.Calls;
    Require((await client.CreateAsync("synthetic-store", "synthetic-secret", new Uri("http://localhost/"), snapshot, "SYNTHETIC-TXN")).Outcome == SandboxSessionOutcome.RejectedInput && handler.Calls == calls, "Unsafe callback origin was accepted.");
    Require((await client.CreateAsync("synthetic-store", "synthetic-secret", origin, new SandboxPriceSnapshot { AmountPaisa = 999 }, "SYNTHETIC-TXN")).Outcome == SandboxSessionOutcome.RejectedInput && handler.Calls == calls, "Out-of-range amount was sent.");
}
static async Task SandboxDispatchIsClaimedOnce()
{
    foreach (var timeout in new[] { false, true })
    {
        var (connection, db) = await Setup();
        await using (connection) await using (db)
        {
            await EnableBookingActors(db);
            db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
            var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", Status = BookingStatus.Accepted, StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200, DurationMinutes = 30 };
            var rate = new TutorRateDecision { TutorUserId = "student-b", ActorUserId = "fictional-admin", HourlyRateBdt = 500 };
            db.BookingRequests.Add(booking); db.TutorRateDecisions.Add(rate); await db.SaveChangesAsync();
            var key = await SandboxPriceSnapshotService.CaptureAsync(db, "student-a", booking.Id, rate.Id, booking.StartUnixSeconds, 30, 1);
            Require(key is not null, "Synthetic snapshot was not captured.");
            var handler = new SyntheticSessionHandler { Body = "{\"status\":\"SUCCESS\",\"sessionkey\":\"SYNTHETICSESSION\",\"GatewayPageURL\":\"https://sandbox.sslcommerz.com/EasyCheckOut/synthetic\"}", ThrowTimeout = timeout };
            using var client = new SandboxSessionClient(handler);
            var origin = new Uri("https://fictional.example.invalid/");
            async Task<SandboxDispatchResult> Send(string owner, string? store = "synthetic-store") =>
                await SandboxSessionDispatchService.DispatchAsync(db, client, owner, key, store, "synthetic-secret", origin);
            Require((await Send("student-a", null)).Outcome == SandboxDispatchOutcome.RejectedBeforeClaim && !await db.SandboxPaymentIntents.AnyAsync(), "Invalid configuration created an intent.");
            Require((await Send("student-b")).Outcome == SandboxDispatchOutcome.RejectedBeforeClaim && handler.Calls == 0, "Different owner dispatched.");
            await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
            Require((await Send("student-a")).Outcome == SandboxDispatchOutcome.RejectedBeforeClaim && handler.Calls == 0, "Unconfirmed student dispatched.");
            await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
            var first = await Send("student-a");
            Require(first.Outcome == (timeout ? SandboxDispatchOutcome.Unknown : SandboxDispatchOutcome.ReadyForSandboxRedirect), "Synthetic dispatch outcome was incorrect.");
            Require(handler.Calls == 1 && (await db.SandboxPaymentIntents.AsNoTracking().SingleAsync()).DispatchClaimedAtUtc.HasValue, "Provider was not called exactly once after a claim.");
            Require(!first.ToString().Contains("synthetic", StringComparison.OrdinalIgnoreCase), "Dispatch result string exposed a URL.");
            if (!timeout) Require(handler.Amount == "250.00" && handler.Currency == "BDT" && first.GatewayUrl?.Host == "sandbox.sslcommerz.com", "Server snapshot or sandbox URL was incorrect.");
            Require((await Send("student-a")).Outcome == SandboxDispatchOutcome.Unknown && handler.Calls == 1, "Dispatch or timeout was automatically retried.");
            Require(!await db.SandboxValidationEvidence.AnyAsync(), "Dispatch fabricated validation evidence.");
        }
    }
}
static Task FaqUnknownReturnsEmpty()
{
    var result = new FaqController().Index("no-such-local-answer-834752") as ViewResult;
    Require(result?.Model is IReadOnlyList<FaqEntry> entries && entries.Count == 0, "Unknown query returned an answer.");
    return Task.CompletedTask;
}
static BookingsController Bookings(ApplicationDbContext db, string id, string role)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
    return new BookingsController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static async Task BookingRequiresEligibleTutor()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        (await db.Users.SingleAsync(x => x.Id == "student-a")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "booking-student-role", Name = AppRoles.Student, NormalizedName = "STUDENT" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-a", RoleId = "booking-student-role" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor", IsDiscoverable = true });
        await db.SaveChangesAsync();
        var input = new BookingInput { TutorUserId = "student-b", StartUtc = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture), DurationMinutes = 60 };
        Require(await Bookings(db, "student-a", AppRoles.Student).RequestSession(input) is NotFoundResult, "Tutor without current role accepted a booking.");
        db.Roles.Add(new IdentityRole { Id = "booking-tutor-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "booking-tutor-role" }); await db.SaveChangesAsync();
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        Require(await Bookings(db, "student-a", AppRoles.Student).RequestSession(input) is NotFoundResult, "Unconfirmed student created a request.");
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "booking-student-role").ExecuteDeleteAsync();
        Require(await Bookings(db, "student-a", AppRoles.Student).RequestSession(input) is NotFoundResult, "Student without current role created a request.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [AspNetUserRoles] ([UserId], [RoleId]) VALUES ({"student-a"}, {"booking-student-role"})");
        Require(await Bookings(db, "student-a", AppRoles.Student).RequestSession(input) is RedirectToActionResult, "Eligible tutor could not receive a request.");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "booking-tutor-role").ExecuteDeleteAsync();
        Require(await Bookings(db, "student-a", AppRoles.Student).RequestSession(input) is NotFoundResult, "Removed tutor role accepted another booking.");
        Require(await db.BookingRequests.CountAsync() == 1 && await db.UserNotifications.CountAsync() == 1, "Ineligible booking or notification was created.");
    }
}
static async Task BookingHistoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        await db.SaveChangesAsync();
        var future = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 86400;
        for (var i = 0; i < 105; i++) db.BookingRequests.Add(new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = future + i * 3600, DurationMinutes = 30 });
        db.BookingRequests.Add(new BookingRequest { StudentUserId = "student-c", TutorUserId = "student-b", StartUnixSeconds = future, DurationMinutes = 30 });
        await db.SaveChangesAsync();
        var student = Bookings(db, "student-a", AppRoles.Student);
        var first = (await student.MyRequests() as ViewResult)?.Model as BookingHistoryPage;
        Require(first is not null && first.Requests.Count == 100 && first.NextBeforeId.HasValue && first.Requests.All(x => x.StudentUserId == "student-a" && x.Tutor is not null), "Student page was incorrect or leaked bookings.");
        var cursor = first!.NextBeforeId!.Value;
        var firstIds = first.Requests.Select(x => x.Id).ToHashSet();
        db.BookingRequests.Add(new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = future, DurationMinutes = 30 });
        await db.SaveChangesAsync();
        var older = (await student.MyRequests(cursor) as ViewResult)?.Model as BookingHistoryPage;
        Require(older is not null && older.Requests.Count == 5 && !older.NextBeforeId.HasValue && older.Requests.All(x => x.StudentUserId == "student-a" && x.Id < cursor && !firstIds.Contains(x.Id)), "Older student page was incorrect.");
        var tutor = Bookings(db, "student-b", AppRoles.Tutor);
        var tutorFirst = (await tutor.Inbox() as ViewResult)?.Model as BookingHistoryPage;
        Require(tutorFirst is not null && tutorFirst.Requests.Count == 100 && tutorFirst.NextBeforeId.HasValue && tutorFirst.Requests.All(x => x.TutorUserId == "student-b"), "Tutor page was incorrect.");
        var tutorOlder = (await tutor.Inbox(tutorFirst!.NextBeforeId) as ViewResult)?.Model as BookingHistoryPage;
        Require(tutorOlder is not null && tutorOlder.Requests.Count == 7 && tutorOlder.Requests.All(x => x.TutorUserId == "student-b"), "Older tutor page was incorrect.");
        var outsider = (await Bookings(db, "student-c", AppRoles.Tutor).Inbox() as ViewResult)?.Model as BookingHistoryPage;
        Require(outsider is not null && outsider.Requests.Count == 0, "Another tutor saw booking history.");
        Require(await student.MyRequests(0) is BadRequestResult && await tutor.Inbox(0) is BadRequestResult, "Invalid booking cursor was accepted.");
    }
}
static async Task EnableBookingActors(ApplicationDbContext db)
{
    (await db.Users.SingleAsync(x => x.Id == "student-a")).EmailConfirmed = true;
    (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
    db.Roles.AddRange(new IdentityRole { Id = "booking-student", Name = AppRoles.Student, NormalizedName = "STUDENT" },
        new IdentityRole { Id = "booking-tutor", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
    db.UserRoles.AddRange(new IdentityUserRole<string> { UserId = "student-a", RoleId = "booking-student" },
        new IdentityUserRole<string> { UserId = "student-b", RoleId = "booking-tutor" });
    await db.SaveChangesAsync();
}
static async Task BookingCancelCompletionSnapshots()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        await EnableBookingActors(db);
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var future = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = now + 7200, DurationMinutes = 60, Status = BookingStatus.Accepted };
        var past = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = now - 7200, DurationMinutes = 60, Status = BookingStatus.Accepted };
        db.BookingRequests.AddRange(future, past); await db.SaveChangesAsync();
        var student = Bookings(db, "student-a", AppRoles.Student);
        var tutor = Bookings(db, "student-b", AppRoles.Tutor);
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "booking-student").ExecuteDeleteAsync();
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 60, future.ConversationVersion) is NotFoundResult, "Removed Student role cancelled a booking.");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES ('student-a', 'booking-student')");
        await db.Users.Where(x => x.Id == "student-b").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        Require(await tutor.Complete(past.Id, past.StartUnixSeconds, 60, past.ConversationVersion) is NotFoundResult, "Unconfirmed tutor completed a booking.");
        await db.Users.Where(x => x.Id == "student-b").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        Require(await student.Cancel(future.Id, BookingStatus.Pending, future.StartUnixSeconds, 60, future.ConversationVersion) is NotFoundResult, "Stale booking status was cancelled.");
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds + 60, 60, future.ConversationVersion) is NotFoundResult, "Stale booking time was cancelled.");
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 30, future.ConversationVersion) is NotFoundResult, "Stale booking duration was cancelled.");
        Require(await Bookings(db, "student-c", AppRoles.Student).Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 60, future.ConversationVersion) is NotFoundResult, "Outsider cancelled a booking.");
        Require(await tutor.Complete(past.Id, past.StartUnixSeconds, 30, past.ConversationVersion) is NotFoundResult && await tutor.Complete(future.Id, future.StartUnixSeconds, 60, future.ConversationVersion) is NotFoundResult, "Stale or future session was completed.");
        Require(await Bookings(db, "student-c", AppRoles.Tutor).Complete(past.Id, past.StartUnixSeconds, 60, past.ConversationVersion) is NotFoundResult, "Another tutor completed a booking.");
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 60, future.ConversationVersion + 1) is NotFoundResult, "Different booking version was cancelled.");
        Require(await tutor.Complete(past.Id, past.StartUnixSeconds, 60, past.ConversationVersion + 1) is NotFoundResult, "Different booking version was completed.");
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 60, 0) is BadRequestResult && await tutor.Complete(past.Id, past.StartUnixSeconds, 60, 0) is BadRequestResult, "Missing booking versions were accepted.");
        Require(!await db.UserNotifications.AnyAsync(), "Rejected stale actions created notifications.");
        Require(await tutor.Complete(past.Id, past.StartUnixSeconds, 60, past.ConversationVersion) is RedirectToActionResult, "Tutor could not complete current past session.");
        Require(await student.Cancel(future.Id, BookingStatus.Accepted, future.StartUnixSeconds, 60, future.ConversationVersion) is RedirectToActionResult, "Student could not cancel current request.");
        Require((await db.BookingRequests.AsNoTracking().SingleAsync(x => x.Id == past.Id)).Status == BookingStatus.Completed && (await db.BookingRequests.AsNoTracking().SingleAsync(x => x.Id == future.Id)).Status == BookingStatus.Cancelled, "Current booking actions did not persist.");
        Require(await db.UserNotifications.CountAsync() == 2, "Successful actions did not create exactly two notifications.");
        Require(await student.Cancel(future.Id, BookingStatus.Completed, future.StartUnixSeconds, 60, future.ConversationVersion) is BadRequestResult && await tutor.Complete(past.Id, 0, 60, past.ConversationVersion) is BadRequestResult, "Malformed snapshots were accepted.");
    }
}
static async Task BookingOwnerAndState()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        await EnableBookingActors(db);
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor", IsDiscoverable = true });
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        await db.SaveChangesAsync();
        var record = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200, DurationMinutes = 60 };
        db.BookingRequests.Add(record); await db.SaveChangesAsync();
        await Bookings(db, "student-c", AppRoles.Tutor).Respond(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Pending, "Another tutor changed the request.");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "booking-tutor").ExecuteDeleteAsync();
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Pending && !await db.UserNotifications.AnyAsync(), "Removed tutor role responded or notified.");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES ('student-b', 'booking-tutor')");
        Require(await Bookings(db, "student-b", AppRoles.Tutor).Respond(record.Id, BookingStatus.Cancelled, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion) is BadRequestResult, "Invalid decision was accepted.");
        Require(await Bookings(db, "student-b", AppRoles.Tutor).Respond(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, 0) is BadRequestResult, "Missing response version was accepted.");
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion + 1);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Pending && !await db.UserNotifications.AnyAsync(), "Different version was accepted or notified.");
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Accepted, "Tutor acceptance did not persist.");
        Require(await db.UserNotifications.CountAsync(x => x.RecipientUserId == "student-a" && x.Target == NotificationTarget.StudentBookings) == 1, "Student booking notice missing.");
        Require(await Bookings(db, "student-c", AppRoles.Student).Cancel(record.Id, BookingStatus.Accepted, record.StartUnixSeconds, record.DurationMinutes, record.ConversationVersion) is NotFoundResult, "Another student cancelled the request.");
    }
}
static async Task BookingRejectsOverlap()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        await EnableBookingActors(db);
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor", IsDiscoverable = true });
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        await db.SaveChangesAsync();
        var start = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200;
        db.BookingRequests.Add(new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = start, DurationMinutes = 60, Status = BookingStatus.Accepted });
        var pending = new BookingRequest { StudentUserId = "student-c", TutorUserId = "student-b", StartUnixSeconds = start + 1800, DurationMinutes = 60 };
        db.BookingRequests.Add(pending); await db.SaveChangesAsync();
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(pending.Id, BookingStatus.Accepted, pending.StartUnixSeconds, pending.DurationMinutes, pending.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync(x => x.Id == pending.Id)).Status == BookingStatus.Pending, "Overlapping request was accepted.");
    }
}
static async Task BookingRescheduleResetsStatus()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        await EnableBookingActors(db);
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor", IsDiscoverable = true }); await db.SaveChangesAsync();
        var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 7200, DurationMinutes = 60, Status = BookingStatus.Accepted };
        db.BookingRequests.Add(booking); await db.SaveChangesAsync();
        var future = DateTime.UtcNow.AddDays(3).ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, false));
        await Bookings(db, "student-a", AppRoles.Student).Reschedule(new RescheduleInput { Id = booking.Id, ExpectedStartUnixSeconds = booking.StartUnixSeconds, ExpectedDurationMinutes = booking.DurationMinutes, ExpectedStatus = booking.Status, ExpectedConversationVersion = booking.ConversationVersion, StartUtc = future, DurationMinutes = 45 });
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Accepted && !await db.UserNotifications.AnyAsync(), "Unconfirmed student rescheduled or notified.");
        await db.Users.Where(x => x.Id == "student-a").ExecuteUpdateAsync(s => s.SetProperty(x => x.EmailConfirmed, true));
        var result = await Bookings(db, "student-a", AppRoles.Student).Reschedule(new RescheduleInput { Id = booking.Id, ExpectedStartUnixSeconds = booking.StartUnixSeconds, ExpectedDurationMinutes = booking.DurationMinutes, ExpectedStatus = booking.Status, ExpectedConversationVersion = booking.ConversationVersion, StartUtc = future, DurationMinutes = 45 });
        Require(result is RedirectToActionResult, "Reschedule did not redirect.");
        var updated = await db.BookingRequests.AsNoTracking().SingleAsync();
        Require(updated.Status == BookingStatus.Pending && updated.DurationMinutes == 45, "Reschedule did not return request to pending.");
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(booking.Id, BookingStatus.Accepted, booking.StartUnixSeconds, booking.DurationMinutes, booking.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Pending, "Tutor accepted a different rescheduled time.");
        var noticesBeforeStaleResponse = await db.UserNotifications.CountAsync();
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(booking.Id, BookingStatus.Accepted, updated.StartUnixSeconds, updated.DurationMinutes, booking.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Pending && await db.UserNotifications.CountAsync() == noticesBeforeStaleResponse, "Stale booking version was accepted or notified.");
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(booking.Id, BookingStatus.Accepted, updated.StartUnixSeconds, updated.DurationMinutes, updated.ConversationVersion);
        Require((await db.BookingRequests.AsNoTracking().SingleAsync()).Status == BookingStatus.Accepted, "Tutor could not accept the current time.");
        await Bookings(db, "student-a", AppRoles.Student).Reschedule(new RescheduleInput { Id = booking.Id, ExpectedStartUnixSeconds = updated.StartUnixSeconds, ExpectedDurationMinutes = updated.DurationMinutes, ExpectedStatus = BookingStatus.Pending, ExpectedConversationVersion = updated.ConversationVersion, StartUtc = future, DurationMinutes = 30 });
        var afterStaleEdit = await db.BookingRequests.AsNoTracking().SingleAsync();
        Require(afterStaleEdit.Status == BookingStatus.Accepted && afterStaleEdit.DurationMinutes == 45, "Stale reschedule overwrote the accepted request.");
        // Simulate a changed-and-restored booking time/status with a newer conversation version.
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ConversationVersion, afterStaleEdit.ConversationVersion + 1));
        var notificationCount = await db.UserNotifications.CountAsync();
        await Bookings(db, "student-a", AppRoles.Student).Reschedule(new RescheduleInput { Id = booking.Id, ExpectedStartUnixSeconds = afterStaleEdit.StartUnixSeconds, ExpectedDurationMinutes = afterStaleEdit.DurationMinutes, ExpectedStatus = afterStaleEdit.Status, ExpectedConversationVersion = afterStaleEdit.ConversationVersion, StartUtc = future, DurationMinutes = 30 });
        var afterAba = await db.BookingRequests.AsNoTracking().SingleAsync();
        Require(afterAba.ConversationVersion == afterStaleEdit.ConversationVersion + 1 && afterAba.Status == BookingStatus.Accepted && afterAba.DurationMinutes == 45 && await db.UserNotifications.CountAsync() == notificationCount, "Stale version rescheduled a changed-and-restored booking.");
    }
}
static async Task BookingMessagePrivacy()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        (await db.Users.SingleAsync(x => x.Id == "student-a")).EmailConfirmed = true;
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid", EmailConfirmed = true });
        db.Roles.AddRange(new IdentityRole { Id = "bm-student", Name = AppRoles.Student, NormalizedName = "STUDENT" }, new IdentityRole { Id = "bm-tutor", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        db.UserRoles.AddRange(new IdentityUserRole<string> { UserId = "student-a", RoleId = "bm-student" }, new IdentityUserRole<string> { UserId = "student-b", RoleId = "bm-tutor" }, new IdentityUserRole<string> { UserId = "student-c", RoleId = "bm-student" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        var booking = new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = 2000000000, DurationMinutes = 30, Status = BookingStatus.Accepted };
        db.BookingRequests.Add(booking); await db.SaveChangesAsync();
        static BookingMessagesController AsUser(ApplicationDbContext database, string id, string role)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
            return new BookingMessagesController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a", AppRoles.Student);
        var tutor = AsUser(db, "student-b", AppRoles.Tutor);
        var outsider = AsUser(db, "student-c", AppRoles.Student);
        Require(await outsider.Thread(booking.Id) is NotFoundResult && await outsider.Send(booking.Id, 1, "Other fictional text") is NotFoundResult, "Outsider accessed a session thread.");
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailBookingMessageNotice BEFORE INSERT ON UserNotifications BEGIN SELECT RAISE(ABORT, 'synthetic failure'); END;");
        var noticeFailure = false;
        try { await owner.Send(booking.Id, 1, "Rollback fictional text"); }
        catch (DbUpdateException) { noticeFailure = true; }
        db.ChangeTracker.Clear();
        Require(noticeFailure && !await db.BookingMessages.AsNoTracking().AnyAsync() && !await db.UserNotifications.AsNoTracking().AnyAsync(), "Message was committed despite notice failure.");
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER FailBookingMessageNotice;");
        Require(await owner.Send(booking.Id, 1, " Fictional message ") is RedirectToActionResult, "Participant could not send.");
        var sent = await db.BookingMessages.AsNoTracking().SingleAsync();
        Require(sent.SenderUserId == "student-a" && sent.Body == "Fictional message", "Sender or text was incorrect.");
        var tutorNotice = await db.UserNotifications.AsNoTracking().SingleAsync();
        Require(tutorNotice.RecipientUserId == "student-b" && tutorNotice.Target == NotificationTarget.TutorBookings && !tutorNotice.Message.Contains(sent.Body), "Notice recipient, target or privacy was wrong.");
        Require(await tutor.Send(booking.Id, 1, "Tutor fictional reply") is RedirectToActionResult, "Tutor could not send.");
        Require(await db.UserNotifications.AsNoTracking().AnyAsync(x => x.RecipientUserId == "student-a" && x.Target == NotificationTarget.StudentBookings && !x.Message.Contains("Tutor fictional reply")), "Student notice missing or included message text.");
        var thread = (await tutor.Thread(booking.Id) as ViewResult)?.Model as BookingConversationPage;
        Require(thread is not null && thread.Messages.Count == 2 && thread.Messages.Any(x => x.Id == sent.Id), "Tutor could not read accepted session message.");
        Require(await tutor.Delete(sent.Id, true) is NotFoundResult && await owner.Delete(sent.Id, false) is BadRequestResult, "Sender deletion protections failed.");
        var reschedule = new RescheduleInput { Id = booking.Id, ExpectedStatus = BookingStatus.Accepted, ExpectedStartUnixSeconds = booking.StartUnixSeconds, ExpectedDurationMinutes = booking.DurationMinutes, ExpectedConversationVersion = booking.ConversationVersion, StartUtc = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd'T'HH:mm", System.Globalization.CultureInfo.InvariantCulture), DurationMinutes = 30 };
        Require(await Bookings(db, "student-a", AppRoles.Student).Reschedule(reschedule) is RedirectToActionResult, "Reschedule failed.");
        var updated = await db.BookingRequests.AsNoTracking().SingleAsync(x => x.Id == booking.Id);
        Require(updated.ConversationVersion == 2 && updated.Status == BookingStatus.Pending && await owner.Thread(booking.Id) is NotFoundResult, "Reschedule did not close and rotate the thread.");
        await Bookings(db, "student-b", AppRoles.Tutor).Respond(booking.Id, BookingStatus.Accepted, updated.StartUnixSeconds, updated.DurationMinutes, updated.ConversationVersion);
        var newThread = (await tutor.Thread(booking.Id) as ViewResult)?.Model as BookingConversationPage;
        Require(newThread is not null && newThread.ConversationVersion == 2 && newThread.Messages.Count == 0, "Earlier conversation was visible after reacceptance.");
        Require(await owner.Send(booking.Id, 1, "Stale fictional text") is NotFoundResult, "Old form sent to the new conversation.");
        Require(await owner.Send(booking.Id, 2, "New fictional text") is RedirectToActionResult, "New conversation did not accept a message.");
        await db.BookingRequests.Where(x => x.Id == booking.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BookingStatus.Cancelled));
        Require(await tutor.Thread(booking.Id) is NotFoundResult && await owner.Send(booking.Id, 2, "After cancel") is NotFoundResult, "Closed session allowed thread access or send.");
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "bm-student").ExecuteDeleteAsync();
        var retained = (await owner.MySent() as ViewResult)?.Model as OwnBookingMessagesPage;
        Require(retained is not null && retained.Messages.Count == 2, "Sender could not find retained messages after role removal.");
        Require(await owner.Delete(sent.Id, true) is RedirectToActionResult && !await db.BookingMessages.AsNoTracking().AnyAsync(x => x.Id == sent.Id) && await db.UserNotifications.CountAsync() == 5, "Sender could not delete retained message or notices were unexpectedly deleted.");
        Require(Attribute.IsDefined(typeof(BookingMessagesController).GetMethod("Send")!, typeof(ValidateAntiForgeryTokenAttribute)) && Attribute.IsDefined(typeof(BookingMessagesController).GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Message antiforgery declaration missing.");
    }
}
static TutorsController Tutors(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Tutor)], "test")) };
    return new TutorsController(db)
    {
        ControllerContext = new ControllerContext { HttpContext = context },
        TempData = new TempDataDictionary(context, new MemoryTempDataProvider())
    };
}
static async Task TutorDirectoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Roles.Add(new IdentityRole { Id = "directory-tutor-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        for (var i = 0; i < 105; i++)
        {
            var id = $"tutor-{i:D3}";
            db.Users.Add(new ApplicationUser { Id = id, UserName = id + "@example.invalid", EmailConfirmed = true });
            db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = "directory-tutor-role" });
            db.TutorProfiles.Add(new TutorProfile { UserId = id, DisplayName = "Fictional matching tutor", IsDiscoverable = true });
        }
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Hidden matching tutor", IsDiscoverable = false });
        await db.SaveChangesAsync();
        var controller = Tutors(db, "student-a");
        var first = (await controller.Index("matching") as ViewResult)?.Model as TutorDirectoryPage;
        Require(first is not null && first.Profiles.Count == 100 && first.NextAfterUserId is not null && first.Profiles.All(x => x.IsDiscoverable), "First directory page was incorrect.");
        var older = (await controller.Index("matching", first!.NextAfterUserId) as ViewResult)?.Model as TutorDirectoryPage;
        Require(older is not null && older.Query == "matching" && older.Profiles.Count == 5 && older.NextAfterUserId is null && older.Profiles.All(x => !first.Profiles.Any(y => y.UserId == x.UserId)), "Later directory page was inaccessible or duplicated.");
        var hidden = (await controller.Index("Hidden") as ViewResult)?.Model as TutorDirectoryPage;
        Require(hidden is not null && hidden.Profiles.Count == 0, "Hidden tutor appeared in search.");
        var idToHide = older!.Profiles[0].UserId;
        await db.TutorProfiles.Where(x => x.UserId == idToHide).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDiscoverable, false));
        var refreshed = (await controller.Index("matching", first.NextAfterUserId) as ViewResult)?.Model as TutorDirectoryPage;
        Require(refreshed is not null && refreshed.Profiles.Count == 4 && refreshed.Profiles.All(x => x.UserId != idToHide), "A hidden tutor remained visible after refreshing.");
        Require(await controller.Index(null, " ") is BadRequestResult && await controller.Index(null, new string('x', 451)) is BadRequestResult, "Invalid directory cursor was accepted.");
    }
}
static async Task TutorProfileVisibility()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var controller = Tutors(db, "student-b");
        var input = new TutorProfileInput { DisplayName = "  Fictional tutor  ", IsDiscoverable = false };
        Require(await controller.Profile(input) is ForbidResult, "Unconfirmed user without role saved tutor profile.");
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "tutor-profile-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "tutor-profile-role" }); await db.SaveChangesAsync();
        var result = await controller.Profile(input);
        Require(result is RedirectToActionResult, "Tutor profile did not save.");
        var item = await db.TutorProfiles.AsNoTracking().SingleAsync();
        Require(item.UserId == "student-b" && item.DisplayName == "Fictional tutor" && !item.IsDiscoverable, "Tutor owner or privacy setting is wrong.");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "tutor-profile-role").ExecuteDeleteAsync();
        Require(await controller.Profile(new TutorProfileInput { DisplayName = "Stale request", IsDiscoverable = true }) is ForbidResult, "Removed tutor role restored profile visibility.");
        Require(!(await db.TutorProfiles.AsNoTracking().SingleAsync()).IsDiscoverable, "Stale tutor request changed privacy.");
        var directory = await Tutors(db, "student-a").Index(null) as ViewResult;
        Require(directory?.Model is TutorDirectoryPage page && page.Profiles.Count == 0, "A hidden tutor appeared in directory.");
    }
}
static async Task AlumniProfileIsOwnerScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var controller = Alumni(db, "student-b", AppRoles.Alumni);
        var input = new AlumniProfileInput { DisplayName = "  Fictional alumni  " };
        Require(await controller.Profile(input) is ForbidResult, "Unconfirmed user without role saved alumni profile.");
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "alumni-profile-role", Name = AppRoles.Alumni, NormalizedName = "ALUMNI" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "alumni-profile-role" }); await db.SaveChangesAsync();
        Require(await controller.Profile(input) is RedirectToActionResult, "Alumni profile did not save.");
        var item = await db.AlumniProfiles.AsNoTracking().SingleAsync();
        Require(item.UserId == "student-b" && item.DisplayName == "Fictional alumni" && !item.IsDiscoverable && !item.IsVerifiedByAdmin, "Alumni owner or default privacy is wrong.");
        await db.AlumniProfiles.Where(x => x.UserId == "student-b").ExecuteUpdateAsync(s => s.SetProperty(x => x.IsVerifiedByAdmin, true));
        Require(await controller.Profile(new AlumniProfileInput { DisplayName = "Edited fictional alumni" }) is RedirectToActionResult && (await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsVerifiedByAdmin, "Profile edit changed admin verification.");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "alumni-profile-role").ExecuteDeleteAsync();
        Require(await controller.Profile(new AlumniProfileInput { DisplayName = "Stale request", IsDiscoverable = true }) is ForbidResult, "Removed alumni role restored profile visibility.");
        Require(!(await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsDiscoverable, "Stale alumni request changed privacy.");
    }
}
static async Task ComparisonPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var country = await db.Countries.SingleAsync();
        for (var i = 0; i < 25; i++) db.Universities.Add(new University { CountryId = country.Id, Name = $"Fictional sample {i}", City = "Sample city" });
        await db.SaveChangesAsync();
        var universities = await db.Universities.OrderBy(x => x.Id).ToListAsync();
        foreach (var u in universities.Take(25)) db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = u.Id });
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-b", UniversityId = universities[25].Id });
        await db.SaveChangesAsync();
        var owner = Controller(db, "student-a");
        var first = (await owner.Compare() as ViewResult)?.Model as ShortlistComparisonPage;
        Require(first is not null && first.Universities.Count == 20 && first.NextAfterId.HasValue, "First comparison page is incorrect.");
        var next = (await owner.Compare(first!.NextAfterId) as ViewResult)?.Model as ShortlistComparisonPage;
        Require(next is not null && next.Universities.Count == 5 && !next.NextAfterId.HasValue && next.Universities.All(x => x.Id > first.NextAfterId!.Value && x.Id != universities[25].Id), "Later comparison page omitted or leaked institutions.");
        Require(await owner.Compare(0) is BadRequestResult, "Invalid comparison cursor was accepted.");
        Require(typeof(StudentController).GetCustomAttributes(typeof(ResponseCacheAttribute), true).OfType<ResponseCacheAttribute>().Any(a => a.NoStore), "Student pages lack a no-store declaration.");
    }
}
static async Task ComparisonIsOwnerScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-b", UniversityId = university.Id });
        await db.SaveChangesAsync();
        var result = await Controller(db, "student-a").Compare() as ViewResult;
        Require(result?.Model is ShortlistComparisonPage items && items.Universities.Count == 0, "Another student's shortlist appeared in comparison.");
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = university.Id });
        await db.SaveChangesAsync();
        result = await Controller(db, "student-a").Compare() as ViewResult;
        Require(result?.Model is ShortlistComparisonPage mine && mine.Universities.Count == 1, "Own shortlist did not appear in comparison.");
    }
}
static ExperiencesController Experiences(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Alumni)], "test")) };
    return new ExperiencesController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
}
static async Task RetainedExperiencePrivacy()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.AlumniProfiles.AddRange(new AlumniProfile { UserId = "student-a", DisplayName = "Fictional A" }, new AlumniProfile { UserId = "student-b", DisplayName = "Fictional B" });
        await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-a", Title = $"Fictional post {i}", Body = "Synthetic text" });
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-b", Title = "Other author's post", Body = "Other fictional text" });
        await db.SaveChangesAsync();
        static RetainedExperiencesController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id)], "test")) };
            return new RetainedExperiencesController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a");
        var first = (await owner.Index() as ViewResult)?.Model as RetainedExperiencePage;
        Require(first is not null && first.Posts.Count == 100 && first.NextBeforeId.HasValue && first.Posts.All(x => x.AuthorUserId == "student-a"), "Retained post page was incorrect or leaked another author's post.");
        var cursor = first!.NextBeforeId!.Value;
        var older = (await owner.Index(cursor) as ViewResult)?.Model as RetainedExperiencePage;
        Require(older is not null && older.Posts.Count == 5 && older.Posts.All(x => x.AuthorUserId == "student-a" && x.Id < cursor) && !older.NextBeforeId.HasValue, "Older retained posts were unavailable.");
        var post = older!.Posts[0];
        Require(await AsUser(db, "student-b").Delete(post.Id, post.UpdatedAtUtc, true) is NotFoundResult, "Another author deleted a retained post.");
        Require(await owner.Delete(post.Id, post.UpdatedAtUtc, false) is BadRequestResult && await owner.Index(0) is BadRequestResult, "Confirmation or cursor validation was missing.");
        var newVersion = post.UpdatedAtUtc.AddMinutes(1);
        await db.AlumniExperiences.Where(x => x.Id == post.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAtUtc, newVersion));
        Require(await owner.Delete(post.Id, post.UpdatedAtUtc, true) is RedirectToActionResult && await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == post.Id), "Stale deletion removed a post.");
        Require(await owner.Delete(post.Id, newVersion, true, cursor) is RedirectToActionResult && !await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == post.Id), "Owner could not delete their retained post.");
        Require(Attribute.IsDefined(typeof(RetainedExperiencesController), typeof(AuthorizeAttribute)) && Attribute.IsDefined(typeof(RetainedExperiencesController).GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Retained post authorization declarations are missing.");
    }
}
static async Task OwnExperiencePagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.AlumniProfiles.AddRange(new AlumniProfile { UserId = "student-a", DisplayName = "Fictional A" }, new AlumniProfile { UserId = "student-b", DisplayName = "Fictional B" });
        await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-a", Title = $"Fictional post {i}", Body = "Synthetic text" });
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-b", Title = "Other author's post", Body = "Other fictional text" });
        await db.SaveChangesAsync();
        var owner = Experiences(db, "student-a");
        var first = (await owner.MyPosts() as ViewResult)?.Model as OwnExperiencePage;
        Require(first is not null && first.Posts.Count == 100 && first.NextBeforeId.HasValue && first.Posts.All(x => x.AuthorUserId == "student-a"), "Own first page was incorrect or leaked another author's post.");
        var cursor = first!.NextBeforeId!.Value;
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-a", Title = "New fictional post", Body = "Synthetic text" }); await db.SaveChangesAsync();
        var older = (await owner.MyPosts(cursor) as ViewResult)?.Model as OwnExperiencePage;
        Require(older is not null && older.Posts.Count == 5 && !older.NextBeforeId.HasValue && older.Posts.All(x => x.Id < cursor && x.AuthorUserId == "student-a"), "Older own posts were inaccessible or shifted.");
        var post = older!.Posts[0];
        Require(await Experiences(db, "student-b").Delete(post.Id, post.UpdatedAtUtc, true) is NotFoundResult, "Another author deleted an older post.");
        Require(await owner.Delete(post.Id, post.UpdatedAtUtc, true) is RedirectToActionResult && !await db.AlumniExperiences.AsNoTracking().AnyAsync(x => x.Id == post.Id), "Owner could not delete older post.");
        Require(await owner.MyPosts(0) is BadRequestResult, "Invalid cursor was accepted.");
    }
}
static async Task ExperienceDirectoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        (await db.Users.SingleAsync(x => x.Id == "student-a")).EmailConfirmed = true;
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "directory-alumni-role", Name = AppRoles.Alumni, NormalizedName = "ALUMNI" });
        db.UserRoles.AddRange(new IdentityUserRole<string> { UserId = "student-a", RoleId = "directory-alumni-role" }, new IdentityUserRole<string> { UserId = "student-b", RoleId = "directory-alumni-role" });
        db.AlumniProfiles.AddRange(new AlumniProfile { UserId = "student-a", DisplayName = "Fictional A", IsDiscoverable = true }, new AlumniProfile { UserId = "student-b", DisplayName = "Fictional B", IsDiscoverable = false });
        await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-a", Title = $"Fictional post {i}", Body = "Synthetic text" });
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-b", Title = "Hidden post", Body = "Synthetic text" });
        await db.SaveChangesAsync();
        var controller = Experiences(db, "student-b");
        var first = (await controller.Index() as ViewResult)?.Model as ExperienceDirectoryPage;
        Require(first is not null && first.Posts.Count == 100 && first.NextBeforeId.HasValue && first.Posts.All(x => x.AuthorUserId == "student-a"), "First directory page leaked or omitted experiences.");
        var cursor = first!.NextBeforeId!.Value;
        db.AlumniExperiences.Add(new AlumniExperience { AuthorUserId = "student-a", Title = "New fictional post", Body = "Synthetic text" }); await db.SaveChangesAsync();
        var older = (await controller.Index(cursor) as ViewResult)?.Model as ExperienceDirectoryPage;
        Require(older is not null && older.Posts.Count == 5 && !older.NextBeforeId.HasValue && older.Posts.All(x => x.AuthorUserId == "student-a" && x.Id < cursor), "Older page leaked or shifted.");
        await db.UserRoles.Where(x => x.UserId == "student-a" && x.RoleId == "directory-alumni-role").ExecuteDeleteAsync();
        var refreshed = (await controller.Index(cursor) as ViewResult)?.Model as ExperienceDirectoryPage;
        Require(refreshed is not null && refreshed.Posts.Count == 0, "Removed role remained visible on an older page.");
        Require(await controller.Index(0) is BadRequestResult, "Invalid directory cursor was accepted.");
    }
}
static async Task ExperiencesRespectPrivacy()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        (await db.Users.SingleAsync(x => x.Id == "student-b")).EmailConfirmed = true;
        db.Roles.Add(new IdentityRole { Id = "fictional-experience-role", Name = AppRoles.Alumni, NormalizedName = "ALUMNI" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "fictional-experience-role" });
        var profile = new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = false };
        db.AlumniProfiles.Add(profile); await db.SaveChangesAsync();
        Require(await Experiences(db, "student-b").Create(new ExperienceInput { Title = "Fictional story", Body = "Synthetic text." }) is RedirectToActionResult, "Experience was not saved.");
        var post = await db.AlumniExperiences.SingleAsync();
        var hidden = await Experiences(db, "student-a").Index() as ViewResult;
        Require(hidden?.Model is ExperienceDirectoryPage invisible && invisible.Posts.Count == 0, "A private author's post was visible.");
        Require(await Experiences(db, "student-a").Edit(new ExperienceInput { Id = post.Id, Title = "Other", Body = "Changed" }) is NotFoundResult, "Another user's post was editable.");
        profile.IsDiscoverable = true; await db.SaveChangesAsync();
        var shown = await Experiences(db, "student-a").Index() as ViewResult;
        Require(shown?.Model is ExperienceDirectoryPage visible && visible.Posts.Count == 1, "A discoverable author's post was not shown.");
        Require(await Experiences(db, "student-b").Delete(post.Id, post.UpdatedAtUtc, false) is BadRequestResult, "Post deletion did not require confirmation.");
        Require(await Experiences(db, "student-a").Delete(post.Id, post.UpdatedAtUtc, true) is NotFoundResult, "Another user could delete the post.");
        Require(await Experiences(db, "student-b").Edit(new ExperienceInput { Id = post.Id, Title = "Updated fictional story", Body = "Updated synthetic text", ExpectedUpdatedAtUtc = post.UpdatedAtUtc }) is RedirectToActionResult, "Owner could not edit the post.");
        Require(await Experiences(db, "student-b").Edit(new ExperienceInput { Id = post.Id, Title = "Stale", Body = "Stale", ExpectedUpdatedAtUtc = post.UpdatedAtUtc }) is ViewResult, "Stale post edit was not rejected.");
        await Experiences(db, "student-b").Delete(post.Id, post.UpdatedAtUtc, true);
        var current = await db.AlumniExperiences.AsNoTracking().SingleAsync();
        Require(current.Title == "Updated fictional story", "Stale post edit or deletion succeeded.");
        await db.UserRoles.Where(x => x.UserId == "student-b" && x.RoleId == "fictional-experience-role").ExecuteDeleteAsync();
        Require(await Experiences(db, "student-b").Create(new ExperienceInput { Title = "Removed role", Body = "Synthetic text" }) is ForbidResult, "Removed alumni role created a post.");
        Require(await Experiences(db, "student-b").Edit(new ExperienceInput { Id = post.Id, Title = "Removed role", Body = "Synthetic text", ExpectedUpdatedAtUtc = current.UpdatedAtUtc }) is ForbidResult, "Removed alumni role edited a post.");
        Require((await db.AlumniExperiences.AsNoTracking().SingleAsync()).Title == "Updated fictional story", "Removed role altered the post.");
        var removed = await Experiences(db, "student-a").Index() as ViewResult;
        Require(removed?.Model is ExperienceDirectoryPage afterRemoval && afterRemoval.Posts.Count == 0, "Post remained visible after role removal.");
        Require(await Experiences(db, "student-b").Delete(post.Id, current.UpdatedAtUtc, true) is RedirectToActionResult, "Owner could not delete current post.");
        Require(!await db.AlumniExperiences.AsNoTracking().AnyAsync(), "Post deletion failed.");
    }
}
static async Task AlumniVerificationIsAudited()
{
    await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True"); await connection.OpenAsync();
    var services = new ServiceCollection(); services.AddLogging(); services.AddDataProtection();
    services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
    services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
    await using var provider = services.BuildServiceProvider(); using var scope = provider.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await db.Database.EnsureCreatedAsync();
    Require((await roles.CreateAsync(new IdentityRole(AppRoles.Alumni))).Succeeded, "Alumni role setup failed.");
    var target = new ApplicationUser { UserName = "synthetic-alumni@example.invalid", Email = "synthetic-alumni@example.invalid" };
    Require((await users.CreateAsync(target, "SyntheticPassword1!")).Succeeded, "Synthetic account creation failed.");
    Require((await users.ConfirmEmailAsync(target, await users.GenerateEmailConfirmationTokenAsync(target))).Succeeded, "Synthetic confirmation failed.");
    Require((await users.AddToRoleAsync(target, AppRoles.Alumni)).Succeeded, "Alumni role assignment failed.");
    db.AlumniProfiles.Add(new AlumniProfile { UserId = target.Id, DisplayName = "Fictional alumni" }); await db.SaveChangesAsync();
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "other-admin"), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test")) };
    var controller = new AdminController(db, users, roles) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
    Require(await controller.SetAlumniVerification(target.Id, true, false) is BadRequestResult && !await db.AdminAuditEntries.AnyAsync() && !(await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsVerifiedByAdmin, "Verification without confirmation was accepted or audited.");
    Require(await controller.SetAlumniVerification(target.Id, true, true) is RedirectToActionResult, "Administrator verification did not redirect.");
    Require((await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsVerifiedByAdmin, "Verification was not stored.");
    Require(await db.AdminAuditEntries.CountAsync(x => x.TargetUserId == target.Id && x.Action == "AlumniVerified") == 1, "Verification audit was not recorded.");
    Require(await db.UserNotifications.CountAsync(x => x.RecipientUserId == target.Id && x.Target == NotificationTarget.AlumniProfile) == 1, "Verification notice was not recorded.");
    Require(await controller.SetAlumniVerification(target.Id, true, true) is RedirectToActionResult && await db.AdminAuditEntries.CountAsync() == 1 && await db.UserNotifications.CountAsync() == 1, "Repeated verification created duplicate audit or notification.");
    Require((await users.RemoveFromRoleAsync(target, AppRoles.Alumni)).Succeeded, "Synthetic role removal failed.");
    Require(await controller.SetAlumniVerification(target.Id, false, true) is RedirectToActionResult && !(await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsVerifiedByAdmin, "Badge could not be removed from ineligible alumni.");
    Require(await controller.SetAlumniVerification(target.Id, true, true) is RedirectToActionResult && !(await db.AlumniProfiles.AsNoTracking().SingleAsync()).IsVerifiedByAdmin, "Removed role was verified.");
    Require(await db.AdminAuditEntries.CountAsync() == 2 && await db.UserNotifications.CountAsync() == 2, "Rejected or repeated verification created audit/notification.");
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, target.Id), new Claim(ClaimTypes.Role, AppRoles.Admin)], "test"));
    Require(await controller.SetAlumniVerification(target.Id, true, true) is ForbidResult, "Self-verification was allowed.");
}
static DocumentsController Documents(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
    return new DocumentsController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
}
static async Task DocumentPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 205; i++) db.DocumentRecords.Add(new DocumentRecord { UserId = "student-a", Label = $"Fictional {i}", Kind = "Fictional" });
        db.DocumentRecords.Add(new DocumentRecord { UserId = "student-b", Label = "Other person's fictional record", Kind = "Fictional" });
        await db.SaveChangesAsync();
        var owner = Documents(db, "student-a");
        var first = (await owner.Index() as ViewResult)?.Model as DocumentPage;
        Require(first is not null && first.Records.Count == 200 && first.NextBeforeId.HasValue && first.Records.All(x => x.UserId == "student-a"), "Latest document page was incorrect or leaked records.");
        var cursor = first!.NextBeforeId!.Value;
        var ids = first.Records.Select(x => x.Id).ToHashSet();
        db.DocumentRecords.Add(new DocumentRecord { UserId = "student-a", Label = "New fictional record", Kind = "Fictional" });
        await db.SaveChangesAsync();
        var older = (await owner.Index(cursor) as ViewResult)?.Model as DocumentPage;
        Require(older is not null && older.Records.Count == 5 && !older.NextBeforeId.HasValue && older.Records.All(x => x.UserId == "student-a" && x.Id < cursor && !ids.Contains(x.Id)), "Older document page was incorrect.");
        var other = (await Documents(db, "student-b").Index(cursor) as ViewResult)?.Model as DocumentPage;
        Require(other is not null && other.Records.All(x => x.UserId == "student-b"), "Another owner could read these records with a cursor.");
        Require(await owner.Index(0) is BadRequestResult, "Invalid document cursor was accepted.");
    }
}
static async Task DocumentMetadataOwnership()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var owner = Documents(db, "student-a");
        Require(await owner.Create(new DocumentInput { Label = "Synthetic document", Kind = "Sample", Status = DocumentRecordStatus.ToPrepare }) is RedirectToActionResult, "Metadata creation failed.");
        var record = await db.DocumentRecords.AsNoTracking().SingleAsync();
        Require(record.UserId == "student-a", "Owner was not derived from the session.");
        var otherView = await Documents(db, "student-b").Index() as ViewResult;
        Require(otherView?.Model is DocumentPage page && page.Records.Count == 0, "Another student's metadata was visible.");
        var update = new DocumentInput { Id = record.Id, ExpectedRevision = 1, Label = "Updated label", Kind = "Sample", Status = DocumentRecordStatus.Ready };
        Require(await Documents(db, "student-b").Update(update) is NotFoundResult, "Another student's metadata was editable.");
        await owner.Update(update);
        await owner.Update(new DocumentInput { Id = record.Id, ExpectedRevision = 1, Label = "Stale label", Kind = "Sample", Status = DocumentRecordStatus.Submitted });
        var current = await db.DocumentRecords.AsNoTracking().SingleAsync();
        Require(current.Label == "Updated label" && current.Revision == 2 && current.Status == DocumentRecordStatus.Ready, "Stale edit overwrote the current record.");
        Require(await owner.Delete(record.Id, 2, false) is BadRequestResult, "Deletion did not require confirmation.");
        Require(await Documents(db, "student-b").Delete(record.Id, 2, true) is NotFoundResult, "Another student could delete metadata.");
        Require(await owner.Delete(record.Id, 1, true) is RedirectToActionResult, "Stale deletion did not redirect.");
        Require(await db.DocumentRecords.AsNoTracking().AnyAsync(x => x.Id == record.Id), "Stale or unauthorized deletion removed metadata.");
        Require(await owner.Delete(record.Id, 2, true) is RedirectToActionResult, "Owner could not delete current metadata.");
        Require(!await db.DocumentRecords.AsNoTracking().AnyAsync(x => x.Id == record.Id), "Confirmed deletion did not remove metadata.");
    }
}
static NotificationsController Notifications(ApplicationDbContext db, string id)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id)], "test")) };
    return new NotificationsController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
}
static async Task NotificationsArePrivate()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var notice = new UserNotification { RecipientUserId = "student-b", Message = "Synthetic notice", Target = NotificationTarget.StudentConnections };
        db.UserNotifications.Add(notice); await db.SaveChangesAsync();
        var otherView = await Notifications(db, "student-a").Index() as ViewResult;
        Require(otherView?.Model is NotificationPage page && page.Items.Count == 0, "Another user's notices were visible.");
        Require(await Notifications(db, "student-a").MarkRead(notice.Id) is NotFoundResult, "Another user marked the notice read.");
        Require(await Notifications(db, "student-a").Delete(notice.Id, true) is NotFoundResult, "Another user deleted the notice.");
        Require(await Notifications(db, "student-b").Delete(notice.Id, false) is BadRequestResult, "Deletion did not require confirmation.");
        Require(await Notifications(db, "student-b").MarkRead(notice.Id) is RedirectToActionResult, "Owner could not mark notice read.");
        Require((await db.UserNotifications.AsNoTracking().SingleAsync()).IsRead, "Read status was not stored.");
        Require(await Notifications(db, "student-b").Delete(notice.Id, true) is RedirectToActionResult, "Owner could not delete notice.");
        Require(!await db.UserNotifications.AsNoTracking().AnyAsync(), "Deleted notice still exists.");
    }
}
static async Task NotificationPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 205; i++)
            db.UserNotifications.Add(new UserNotification { RecipientUserId = "student-a", Message = $"Fictional notice {i}", Target = NotificationTarget.StudentBookings });
        db.UserNotifications.Add(new UserNotification { RecipientUserId = "student-b", Message = "Other fictional notice", Target = NotificationTarget.StudentBookings });
        await db.SaveChangesAsync();
        var controller = Notifications(db, "student-a");
        var latest = (await controller.Index() as ViewResult)?.Model as NotificationPage;
        Require(latest is not null && latest.Items.Count == 200 && latest.NextBeforeId.HasValue, "Latest notice page is incorrect.");
        var cursor = latest!.NextBeforeId!.Value;
        var latestIds = latest.Items.Select(x => x.Id).ToHashSet();
        db.UserNotifications.Add(new UserNotification { RecipientUserId = "student-a", Message = "New fictional notice", Target = NotificationTarget.StudentBookings });
        await db.SaveChangesAsync();
        var older = (await controller.Index(cursor) as ViewResult)?.Model as NotificationPage;
        Require(older is not null && older.Items.Count == 5 && !older.NextBeforeId.HasValue && older.BeforeId == cursor, "Older notice page is incorrect.");
        Require(older!.Items.All(x => x.RecipientUserId == "student-a" && x.Id < cursor && !latestIds.Contains(x.Id)), "Notice pagination leaked another owner or overlapped.");
        Require(await controller.Index(0) is BadRequestResult, "Invalid cursor was accepted.");
        var other = (await Notifications(db, "student-b").Index(cursor) as ViewResult)?.Model as NotificationPage;
        Require(other is not null && other.Items.All(x => x.RecipientUserId == "student-b"), "Cursor exposed another user's notices.");
    }
}
static MessagesController Messages(ApplicationDbContext db, string id, string role)
{
    var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
    return new MessagesController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
}
static async Task ConversationPrivacy()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = true });
        await db.SaveChangesAsync();
        var link = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Accepted };
        db.ConnectRequests.Add(link); await db.SaveChangesAsync();
        Require(await Messages(db, "student-c", AppRoles.Student).Thread(link.Id) is NotFoundResult, "An outsider could read a conversation.");
        Require(await Messages(db, "student-c", AppRoles.Student).Send(new MessageInput { ConnectionId = link.Id, Body = "Synthetic message" }) is NotFoundResult, "An outsider could send a message.");
        Require(await Messages(db, "student-a", AppRoles.Student).Send(new MessageInput { ConnectionId = link.Id, Body = "Synthetic message" }) is RedirectToActionResult, "A participant could not send.");
        var inbox = await Messages(db, "student-b", AppRoles.Alumni).Thread(link.Id) as ViewResult;
        Require(inbox?.Model is ConversationPage page && page.Messages.Count == 1, "The other participant could not read the message.");
        Require(await Alumni(db, "student-b", AppRoles.Alumni).Disconnect(link.Id) is RedirectToActionResult, "Participant could not disconnect.");
        Require(await Messages(db, "student-a", AppRoles.Student).Thread(link.Id) is NotFoundResult, "Disconnected messages remained accessible.");
        Require(await db.ConnectionMessages.CountAsync() == 1, "Disconnect unexpectedly deleted retained messages.");
    }
}
static async Task ConversationPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "outsider", UserName = "outsider@example.invalid" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = true });
        await db.SaveChangesAsync();
        var link = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Accepted };
        db.ConnectRequests.Add(link); await db.SaveChangesAsync();
        for (var i = 0; i < 205; i++)
            db.ConnectionMessages.Add(new ConnectionMessage { ConnectRequestId = link.Id, SenderUserId = "student-a", Body = $"Fictional {i}" });
        await db.SaveChangesAsync();
        var controller = Messages(db, "student-a", AppRoles.Student);
        var latest = (await controller.Thread(link.Id) as ViewResult)?.Model as ConversationPage;
        Require(latest is not null && latest.Messages.Count == 200 && latest.OlderBeforeId.HasValue && !latest.IsOlderPage, "Latest page or cursor is incorrect.");
        var cursor = latest!.OlderBeforeId!.Value;
        var latestIds = latest.Messages.Select(x => x.Id).ToHashSet();
        db.ConnectionMessages.Add(new ConnectionMessage { ConnectRequestId = link.Id, SenderUserId = "student-a", Body = "New fictional message" });
        await db.SaveChangesAsync();
        var older = (await controller.Thread(link.Id, cursor) as ViewResult)?.Model as ConversationPage;
        Require(older is not null && older.IsOlderPage && older.Messages.Count == 5 && !older.OlderBeforeId.HasValue, "Older page is incomplete.");
        Require(older!.Messages.All(x => !latestIds.Contains(x.Id) && x.Id < cursor), "Message pages overlap or cursor was ignored.");
        var export = await controller.Download(link.Id) as FileContentResult;
        var exportText = export is null ? "" : System.Text.Encoding.UTF8.GetString(export.FileContents);
        Require(exportText.Contains("Fictional 204\n") && exportText.Contains("New fictional message\n") && !exportText.Contains("Fictional 0\n"), "Export was not limited to the latest messages.");
        Require(await Messages(db, "outsider", AppRoles.Student).Thread(link.Id, cursor) is NotFoundResult, "Outsider could read older messages.");
        Require(await controller.Thread(link.Id, 0) is BadRequestResult, "Invalid cursor was accepted.");
        await db.ConnectRequests.Where(x => x.Id == link.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConnectStatus.Cancelled));
        Require(await controller.Thread(link.Id, cursor) is NotFoundResult, "Disconnected history remained readable.");
    }
}
static async Task ConversationDeletion()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = true });
        await db.SaveChangesAsync();
        var link = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Accepted };
        db.ConnectRequests.Add(link); await db.SaveChangesAsync();
        var first = new ConnectionMessage { ConnectRequestId = link.Id, SenderUserId = "student-a", Body = "Fictional message" };
        var second = new ConnectionMessage { ConnectRequestId = link.Id, SenderUserId = "student-a", Body = "Another fictional message" };
        db.ConnectionMessages.AddRange(first, second); await db.SaveChangesAsync();
        var student = Messages(db, "student-a", AppRoles.Student);
        var exported = await student.Download(link.Id) as FileContentResult;
        Require(exported is not null && exported.FileDownloadName == "fictional-connection-messages.txt" && System.Text.Encoding.UTF8.GetString(exported.FileContents).Contains("Fictional message"), "Sender could not export the conversation.");
        Require(await Messages(db, "student-b", AppRoles.Alumni).Download(link.Id) is FileContentResult, "Other participant could not export the conversation.");
        Require(await Messages(db, "student-c", AppRoles.Student).Download(link.Id) is NotFoundResult, "Outsider exported the conversation.");
        Require(await student.Delete(link.Id, first.Id, false) is BadRequestResult, "Deletion without confirmation was accepted.");
        Require(await Messages(db, "student-b", AppRoles.Alumni).Delete(link.Id, first.Id, true) is NotFoundResult, "Recipient deleted another sender's message.");
        Require(await Messages(db, "student-c", AppRoles.Student).Delete(link.Id, first.Id, true) is NotFoundResult, "Outsider deleted a message.");
        Require(await student.Delete(link.Id + 1, first.Id, true) is NotFoundResult, "Wrong connection deleted a message.");
        Require(await student.Delete(link.Id, first.Id, true, 100) is RedirectToActionResult, "Sender could not delete message.");
        Require(!await db.ConnectionMessages.AsNoTracking().AnyAsync(x => x.Id == first.Id), "Message remained after deletion.");
        await db.ConnectRequests.Where(x => x.Id == link.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, ConnectStatus.Cancelled));
        Require(await student.Delete(link.Id, second.Id, true) is NotFoundResult, "Disconnected message was deleted.");
        Require(await student.Download(link.Id) is NotFoundResult, "Disconnected conversation was exported.");
        Require(await db.ConnectionMessages.AsNoTracking().AnyAsync(x => x.Id == second.Id), "Disconnected message did not remain retained.");
    }
}
static async Task RetainedMessagesArePrivate()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.AlumniProfiles.Add(new AlumniProfile { UserId = "student-b", DisplayName = "Fictional alumni", IsDiscoverable = false });
        await db.SaveChangesAsync();
        var closed = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Cancelled };
        var active = new ConnectRequest { StudentUserId = "student-a", AlumniUserId = "student-b", Status = ConnectStatus.Accepted };
        db.ConnectRequests.AddRange(closed, active); await db.SaveChangesAsync();
        for (var i = 0; i < 102; i++) db.ConnectionMessages.Add(new ConnectionMessage { ConnectRequestId = closed.Id, SenderUserId = "student-a", Body = $"Fictional retained {i}" });
        var other = new ConnectionMessage { ConnectRequestId = closed.Id, SenderUserId = "student-b", Body = "Other participant's fictional text" };
        var activeMessage = new ConnectionMessage { ConnectRequestId = active.Id, SenderUserId = "student-a", Body = "Active fictional message" };
        db.ConnectionMessages.AddRange(other, activeMessage); await db.SaveChangesAsync();
        static RetainedMessagesController AsUser(ApplicationDbContext database, string userId)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test")) };
            return new RetainedMessagesController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a");
        var firstPage = (await owner.Index() as ViewResult)?.Model as RetainedMessagePage;
        Require(firstPage is not null && firstPage.Messages.Count == 100 && firstPage.NextBeforeId.HasValue && firstPage.Messages.All(x => x.SenderUserId == "student-a" && x.ConnectRequestId == closed.Id), "Retained messages leaked or pagination failed.");
        var older = (await owner.Index(firstPage!.NextBeforeId) as ViewResult)?.Model as RetainedMessagePage;
        Require(older is not null && older.Messages.Count == 2 && !older.NextBeforeId.HasValue, "Older retained messages were not available.");
        var download = await owner.Download() as FileContentResult;
        var text = download is null ? "" : System.Text.Encoding.UTF8.GetString(download.FileContents);
        Require(download is not null && download.FileDownloadName == "fictional-retained-sent-messages.txt" && text.Contains("Fictional retained 101\n") && !text.Contains("Fictional retained 1\n") && !text.Contains("Other participant's fictional text") && !text.Contains("Active fictional message"), "Retained export violated ownership, status or page bounds.");
        var olderDownload = await owner.Download(firstPage.NextBeforeId) as FileContentResult;
        var olderText = olderDownload is null ? "" : System.Text.Encoding.UTF8.GetString(olderDownload.FileContents);
        Require(olderText.Contains("Fictional retained 0\n") && olderText.Contains("Fictional retained 1\n") && !olderText.Contains("Fictional retained 2\n"), "Retained export ignored the page cursor.");
        var outsiderDownload = await AsUser(db, "student-c").Download() as FileContentResult;
        Require(outsiderDownload is not null && System.Text.Encoding.UTF8.GetString(outsiderDownload.FileContents) == "Fictional retained sent messages — up to 100, newest first. User-authored content.\n\n", "Outsider downloaded another sender's messages.");
        var otherDownload = await AsUser(db, "student-b").Download() as FileContentResult;
        var otherText = otherDownload is null ? "" : System.Text.Encoding.UTF8.GetString(otherDownload.FileContents);
        Require(otherText.Contains("Other participant's fictional text") && !otherText.Contains("Fictional retained 101\n"), "Other participant's export was not sender-scoped.");
        Require(await owner.Download(0) is BadRequestResult, "Invalid download cursor was accepted.");
        Require(await owner.Index(0) is BadRequestResult, "Invalid retained cursor was accepted.");
        Require(await owner.Delete(other.Id, true) is NotFoundResult, "One participant deleted another sender's retained message.");
        Require(await AsUser(db, "student-c").Delete(firstPage.Messages[0].Id, true) is NotFoundResult, "Outsider deleted retained message.");
        Require(await owner.Delete(activeMessage.Id, true) is NotFoundResult, "Active conversation message was deleted through retained view.");
        Require(await owner.Delete(firstPage.Messages[0].Id, false) is BadRequestResult, "Retained deletion lacked confirmation.");
        Require(await owner.Delete(firstPage.Messages[0].Id, true) is RedirectToActionResult, "Owner could not delete their retained message.");
        Require(!await db.ConnectionMessages.AsNoTracking().AnyAsync(x => x.Id == firstPage.Messages[0].Id), "Retained message remained after deletion.");
        Require(Attribute.IsDefined(typeof(RetainedMessagesController), typeof(AuthorizeAttribute)) && Attribute.IsDefined(typeof(RetainedMessagesController).GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Retained message authorization declarations are missing.");
    }
}
static Task SecurityHeaderValues()
{
    var headers = new HeaderDictionary();
    headers["Referrer-Policy"] = "unsafe-url";
    ResponseSecurityHeaders.Apply(headers);
    Require(headers["Referrer-Policy"] == "no-referrer" && headers["X-Content-Type-Options"] == "nosniff", "Expected security header values were not applied.");
    Require(headers["Content-Security-Policy"] == "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'", "Expected local resource policy was not applied.");
    headers["Cache-Control"] = "public, max-age=3600";
    ResponseSecurityHeaders.ApplyDynamicCachePolicy(headers);
    Require(headers["Cache-Control"] == "no-store", "Dynamic cache policy did not replace a permissive value.");
    return Task.CompletedTask;
}
static Task CookieSafetyOptions()
{
    var auth = new Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions();
    CookieSafety.ConfigureIdentity(auth);
    Require(auth.Cookie.SecurePolicy == CookieSecurePolicy.Always && auth.Cookie.HttpOnly == true && auth.Cookie.SameSite == SameSiteMode.Lax && auth.LoginPath == "/Account/Login", "Authentication cookie policy is incomplete.");
    Require(auth.ExpireTimeSpan == TimeSpan.FromHours(8) && auth.SlidingExpiration, "Authentication expiry settings changed.");
    var antiforgery = new Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions();
    CookieSafety.ConfigureAntiforgery(antiforgery);
    Require(antiforgery.Cookie.SecurePolicy == CookieSecurePolicy.Always && antiforgery.Cookie.HttpOnly == true && antiforgery.Cookie.SameSite == SameSiteMode.Lax, "Antiforgery cookie policy is incomplete.");
    return Task.CompletedTask;
}
static Task SecurityAttributesDeclared()
{
    var type = typeof(StudentController);
    Require(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Controller has no Student role requirement.");
    foreach (var name in new[] { "AddToShortlist", "RemoveFromShortlist" })
        Require(Attribute.IsDefined(type.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"{name} has no antiforgery attribute.");
    Require(Attribute.IsDefined(type.GetMethod("Profile", [typeof(StudentProfileInput)])!, typeof(ValidateAntiForgeryTokenAttribute)), "Profile POST has no antiforgery attribute.");
    var planning = typeof(PlanningController);
    Require(planning.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Planning controller has no Student role requirement.");
    foreach (var name in new[] { "Create", "SetStatus", "Delete" })
        Require(Attribute.IsDefined(planning.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"Planning {name} has no antiforgery attribute.");
    var applications = typeof(ApplicationsController);
    Require(applications.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Applications controller has no Student role requirement.");
    foreach (var name in new[] { "Create", "SetStatus", "UpdateDescription", "Delete" })
        Require(Attribute.IsDefined(applications.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"Applications {name} has no antiforgery attribute.");
    var experiences = typeof(ExperiencesController);
    foreach (var name in new[] { "Create", "Edit" })
    {
        var method = experiences.GetMethod(name, [typeof(ExperienceInput)])!;
        Require(method.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Alumni), $"Experience {name} has no Alumni role requirement.");
        Require(Attribute.IsDefined(method, typeof(ValidateAntiForgeryTokenAttribute)), $"Experience {name} has no antiforgery attribute.");
    }
    var deleteExperience = experiences.GetMethod("Delete")!;
    Require(deleteExperience.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Alumni), "Experience delete has no Alumni role requirement.");
    Require(Attribute.IsDefined(deleteExperience, typeof(ValidateAntiForgeryTokenAttribute)), "Experience delete has no antiforgery attribute.");
    var documents = typeof(DocumentsController);
    Require(documents.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Documents controller has no Student role requirement.");
    foreach (var name in new[] { "Create", "Update", "Delete" })
        Require(Attribute.IsDefined(documents.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"Document {name} has no antiforgery attribute.");
    var notifications = typeof(NotificationsController);
    Require(Attribute.IsDefined(notifications, typeof(AuthorizeAttribute)), "Notifications have no authorization requirement.");
    Require(Attribute.IsDefined(notifications.GetMethod("MarkRead")!, typeof(ValidateAntiForgeryTokenAttribute)), "Notification read action has no antiforgery attribute.");
    Require(Attribute.IsDefined(notifications.GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Notification delete action has no antiforgery attribute.");
    var alumni = typeof(AlumniController);
    var messages = typeof(MessagesController);
    Require(messages.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student + "," + AppRoles.Alumni), "Messages have no participant-role requirement.");
    Require(Attribute.IsDefined(messages.GetMethod("Send")!, typeof(ValidateAntiForgeryTokenAttribute)), "Message send has no antiforgery attribute.");
    Require(Attribute.IsDefined(messages.GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Message delete has no antiforgery attribute.");
    Require(Attribute.IsDefined(alumni.GetMethod("Disconnect")!, typeof(ValidateAntiForgeryTokenAttribute)), "Disconnect has no antiforgery attribute.");
    var admin = typeof(AdminController);
    Require(admin.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Admin), "Admin controller is not Admin-only.");
    Require(Attribute.IsDefined(admin.GetMethod("GrantRole")!, typeof(ValidateAntiForgeryTokenAttribute)), "Role grant has no antiforgery attribute.");
    Require(Attribute.IsDefined(admin.GetMethod("RemoveRole")!, typeof(ValidateAntiForgeryTokenAttribute)), "Role removal has no antiforgery attribute.");
    Require(Attribute.IsDefined(admin.GetMethod("SetAlumniVerification")!, typeof(ValidateAntiForgeryTokenAttribute)), "Alumni verification has no antiforgery attribute.");
    Require(Attribute.IsDefined(admin.GetMethod("SetTutorRate")!, typeof(ValidateAntiForgeryTokenAttribute)), "Tutor rate decision has no antiforgery attribute.");
    foreach (var name in new[] { "RequestConnection", "Cancel" })
        Require(alumni.GetMethod(name)!.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), $"{name} has no Student role requirement.");
    foreach (var name in new[] { "Inbox", "Respond" })
        Require(alumni.GetMethod(name)!.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Alumni), $"{name} has no Alumni role requirement.");
    foreach (var name in new[] { "RequestConnection", "Cancel", "Respond" })
        Require(Attribute.IsDefined(alumni.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"{name} has no antiforgery attribute.");
    var tutors = typeof(TutorsController);
    var tutorProfile = tutors.GetMethod("Profile", [typeof(TutorProfileInput)])!;
    Require(tutorProfile.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Tutor), "Tutor profile POST has no Tutor role requirement.");
    Require(Attribute.IsDefined(tutorProfile, typeof(ValidateAntiForgeryTokenAttribute)), "Tutor profile POST has no antiforgery attribute.");
    var alumniProfile = alumni.GetMethod("Profile", [typeof(AlumniProfileInput)])!;
    Require(alumniProfile.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Alumni), "Alumni profile POST has no Alumni role requirement.");
    Require(Attribute.IsDefined(alumniProfile, typeof(ValidateAntiForgeryTokenAttribute)), "Alumni profile POST has no antiforgery attribute.");
    var bookings = typeof(BookingsController);
    foreach (var name in new[] { "Respond", "Complete" })
        Require(bookings.GetMethod(name)!.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Tutor), $"Booking {name} has no Tutor role requirement.");
    foreach (var name in new[] { "Respond", "Complete", "Reschedule", "Cancel" })
        Require(Attribute.IsDefined(bookings.GetMethod(name)!, typeof(ValidateAntiForgeryTokenAttribute)), $"Booking {name} has no antiforgery attribute.");
    return Task.CompletedTask;
}

static async Task DashboardIsOwnerScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.UniversityShortlistEntries.Add(new UniversityShortlistEntry { UserId = "student-a", UniversityId = university.Id });
        db.ApplicationRecords.Add(new ApplicationRecord { UserId = "student-b", UniversityId = university.Id, ProgrammeDescription = "Sample programme" });
        db.PlanningEntries.AddRange(
            new PlanningEntry { UserId = "student-a", Title = "Sample task", Category = PlanningCategory.Eligibility },
            new PlanningEntry { UserId = "student-b", Title = "Other task", Category = PlanningCategory.Eligibility });
        db.PracticeAttempts.AddRange(new PracticeAttempt { UserId = "student-a", Label = "Synthetic practice", Percentage = 50 }, new PracticeAttempt { UserId = "student-b", Label = "Other practice", Percentage = 70 });
        db.SopDrafts.AddRange(new SopDraft { UserId = "student-a", Title = "Fictional draft" }, new SopDraft { UserId = "student-b", Title = "Other fictional draft" });
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        db.BookingRequests.AddRange(new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = 2000000000, DurationMinutes = 30, Status = BookingStatus.Pending }, new BookingRequest { StudentUserId = "student-a", TutorUserId = "student-b", StartUnixSeconds = 2000003600, DurationMinutes = 30, Status = BookingStatus.Completed }, new BookingRequest { StudentUserId = "student-c", TutorUserId = "student-b", StartUnixSeconds = 2000007200, DurationMinutes = 30, Status = BookingStatus.Pending });
        await db.SaveChangesAsync();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var controller = new DashboardController(db) { ControllerContext = new ControllerContext { HttpContext = context } };
        var result = await controller.Index() as ViewResult;
        var page = result?.Model as DashboardPage;
        Require(page is not null && page.ShortlistedInstitutions == 1 && page.Applications == 0 && page.OpenPlanningItems == 1 && page.Documents == 0 && page.UnreadNotifications == 0 && page.PracticeAttempts == 1 && page.SopDrafts == 1 && page.OpenBookings == 1, "Dashboard included another user's data or missed an owned record.");
        Require(Attribute.IsDefined(typeof(DashboardController), typeof(AuthorizeAttribute)), "Dashboard authorization declaration missing.");
        Require(typeof(DashboardController).GetCustomAttributes(typeof(ResponseCacheAttribute), true).OfType<ResponseCacheAttribute>().Any(a => a.NoStore), "Dashboard no-store declaration missing.");
    }
}

static async Task ScholarshipDiscoveryFilters()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.Include(x => x.Country).SingleAsync();
        db.Scholarships.AddRange(new Scholarship { Name = "Sample alpha", UniversityId = university.Id }, new Scholarship { Name = "Sample beta", UniversityId = university.Id });
        await db.SaveChangesAsync();
        var controller = new CatalogController(db);
        var result = await controller.Scholarships("alpha", university.CountryId) as ViewResult;
        var items = result?.Model as IReadOnlyList<Scholarship>;
        Require(items is not null && items.Count == 1 && items[0].Name == "Sample alpha", "Scholarship search returned unexpected results.");
        var empty = await controller.Scholarships("alpha", university.CountryId + 1) as ViewResult;
        Require(empty?.Model is IReadOnlyList<Scholarship> noMatches && noMatches.Count == 0, "Country filtering failed.");
    }
}

static async Task PlanningPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 205; i++) db.PlanningEntries.Add(new PlanningEntry { UserId = "student-a", Title = $"Fictional reminder {i}", Category = PlanningCategory.Application });
        db.PlanningEntries.Add(new PlanningEntry { UserId = "student-a", Title = "Different category", Category = PlanningCategory.Eligibility });
        db.PlanningEntries.Add(new PlanningEntry { UserId = "student-b", Title = "Other owner", Category = PlanningCategory.Application });
        await db.SaveChangesAsync();
        var owner = Planning(db, "student-a");
        var first = (await owner.Index(PlanningCategory.Application) as ViewResult)?.Model as PlanningPage;
        Require(first is not null && first.Entries.Count == 200 && first.NextBeforeId.HasValue && first.Filter == PlanningCategory.Application && first.Entries.All(x => x.UserId == "student-a" && x.Category == PlanningCategory.Application), "Latest planning page leaked or omitted entries.");
        var cursor = first!.NextBeforeId!.Value;
        var firstIds = first.Entries.Select(x => x.Id).ToHashSet();
        db.PlanningEntries.Add(new PlanningEntry { UserId = "student-a", Title = "New fictional reminder", Category = PlanningCategory.Application });
        await db.SaveChangesAsync();
        var older = (await owner.Index(PlanningCategory.Application, cursor) as ViewResult)?.Model as PlanningPage;
        Require(older is not null && older.Filter == PlanningCategory.Application && older.BeforeId == cursor && !older.NextBeforeId.HasValue && older.Entries.Count == 5 && older.Entries.All(x => x.UserId == "student-a" && x.Category == PlanningCategory.Application && x.Id < cursor && !firstIds.Contains(x.Id)), "Older planning page was incorrect.");
        var other = (await Planning(db, "student-b").Index(PlanningCategory.Application, cursor) as ViewResult)?.Model as PlanningPage;
        Require(other is not null && other.Entries.All(x => x.UserId == "student-b"), "A cursor exposed another owner's reminders.");
        Require(await owner.Index(null, 0) is BadRequestResult && await owner.Index((PlanningCategory)999, cursor) is BadRequestResult, "Invalid planning cursor or filter was accepted.");
    }
}
static async Task PlanningCategoryFilter()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.PlanningEntries.AddRange(
            new PlanningEntry { UserId = "student-a", Title = "My test preparation", Category = PlanningCategory.TestPreparation },
            new PlanningEntry { UserId = "student-a", Title = "My SOP reminder", Category = PlanningCategory.SopReview },
            new PlanningEntry { UserId = "student-b", Title = "Other student's reminder", Category = PlanningCategory.TestPreparation });
        await db.SaveChangesAsync();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var controller = new PlanningController(db) { ControllerContext = new ControllerContext { HttpContext = context } };
        var result = await controller.Index(PlanningCategory.TestPreparation) as ViewResult;
        var page = result?.Model as PlanningPage;
        Require(page is not null && page.Filter == PlanningCategory.TestPreparation && page.Input.Category == PlanningCategory.TestPreparation && page.Entries.Count == 1 && page.Entries[0].Title == "My test preparation", "Category filter or owner isolation failed.");
        Require(await controller.Index((PlanningCategory)999) is BadRequestResult, "Invalid category must be rejected.");
    }
}

static async Task ProgrammeDiscoveryFilters()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var university = await db.Universities.SingleAsync();
        db.Programmes.AddRange(
            new Programme { Name = "Sample computing", Level = "Undergraduate", UniversityId = university.Id },
            new Programme { Name = "Sample computing", Level = "Postgraduate", UniversityId = university.Id },
            new Programme { Name = "Sample business", Level = "Undergraduate", UniversityId = university.Id });
        await db.SaveChangesAsync();
        var controller = new CatalogController(db);
        var result = await controller.Programmes("computing", university.CountryId, "Undergraduate") as ViewResult;
        var matches = result?.Model as IReadOnlyList<Programme>;
        Require(matches is not null && matches.Count == 1 && matches[0].Level == "Undergraduate", "Combined filters returned unexpected results.");
        var empty = await controller.Programmes("computing", university.CountryId + 1, null) as ViewResult;
        Require(empty?.Model is IReadOnlyList<Programme> noMatches && noMatches.Count == 0, "Destination filter failed.");
        Require(await controller.Programmes(null, null, new string('x', 81)) is BadRequestResult, "Oversized level must be rejected.");
    }
}

static async Task PlanningEditOwnership()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var entry = new PlanningEntry { UserId = "student-a", Title = "Sample", Category = PlanningCategory.Eligibility };
        db.PlanningEntries.Add(entry);
        await db.SaveChangesAsync();
        static PlanningController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new PlanningController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var outsider = AsUser(db, "student-b");
        Require(await outsider.Edit(entry.Id) is NotFoundResult, "Another user could read the edit form.");
        Require(await outsider.Edit(new PlanningEditInput { Id = entry.Id, Title = "Changed", Category = PlanningCategory.SopReview }) is NotFoundResult, "Another user could edit the record.");
        var owner = AsUser(db, "student-a");
        Require(await owner.Edit(new PlanningEditInput { Id = entry.Id, Title = " ", Category = PlanningCategory.SopReview }) is ViewResult, "Blank title was accepted.");
        owner.ModelState.Clear();
        var originalTimestamp = entry.UpdatedAtUtc;
        Require(await owner.Edit(new PlanningEditInput { Id = entry.Id, Title = " Updated ", Category = PlanningCategory.SopReview, Notes = " Note ", ExpectedUpdatedAtUtc = originalTimestamp }) is RedirectToActionResult, "Owner update failed.");
        var updated = await db.PlanningEntries.AsNoTracking().SingleAsync();
        Require(updated.UserId == "student-a" && updated.Title == "Updated" && updated.Notes == "Note" && updated.Category == PlanningCategory.SopReview, "Owner update is incorrect.");
        owner.ModelState.Clear();
        var stale = await owner.Edit(new PlanningEditInput { Id = entry.Id, Title = "Stale", Category = PlanningCategory.Eligibility, ExpectedUpdatedAtUtc = originalTimestamp });
        Require(stale is ViewResult && !owner.ModelState.IsValid, "Stale edit was not rejected.");
        Require((await db.PlanningEntries.AsNoTracking().SingleAsync()).Title == "Updated", "Stale edit overwrote the newer value.");
        Require(Attribute.IsDefined(typeof(PlanningController).GetMethod("Edit", [typeof(PlanningEditInput)])!, typeof(ValidateAntiForgeryTokenAttribute)), "Edit POST has no antiforgery declaration.");
    }
}

static Task PercentageComparisonValidation()
{
    var controller = new EligibilityController();
    var equal = controller.Compare(new PercentageComparisonInput { Percentage = 75m, Threshold = 75m }) as ViewResult;
    Require(equal?.Model is PercentageComparisonPage { AtOrAboveThreshold: true }, "Equal values should compare at the threshold.");
    var lower = controller.Compare(new PercentageComparisonInput { Percentage = 49.5m, Threshold = 50m }) as ViewResult;
    Require(lower?.Model is PercentageComparisonPage { AtOrAboveThreshold: false }, "Lower percentage comparison failed.");
    var invalid = controller.Compare(new PercentageComparisonInput { Percentage = -1m, Threshold = 101m }) as ViewResult;
    Require(invalid?.Model is PercentageComparisonPage { AtOrAboveThreshold: null } && !controller.ModelState.IsValid, "Out-of-range values were accepted.");
    var type = typeof(EligibilityController);
    Require(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Student role declaration missing.");
    Require(Attribute.IsDefined(type.GetMethod("Compare")!, typeof(ValidateAntiForgeryTokenAttribute)), "Antiforgery declaration missing.");
    return Task.CompletedTask;
}

static async Task PracticeHistoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 205; i++) db.PracticeAttempts.Add(new PracticeAttempt { UserId = "student-a", Label = $"Fictional practice {i}", Percentage = 50 });
        db.PracticeAttempts.Add(new PracticeAttempt { UserId = "student-b", Label = "Other user's fictional practice", Percentage = 60 });
        await db.SaveChangesAsync();
        static PracticeController AsStudent(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new PracticeController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsStudent(db, "student-a");
        var first = (await owner.Index() as ViewResult)?.Model as PracticePage;
        Require(first is not null && first.Attempts.Count == 200 && first.NextBeforeId.HasValue && first.Attempts.All(x => x.UserId == "student-a"), "Latest practice page was incorrect or leaked another user's data.");
        var cursor = first!.NextBeforeId!.Value;
        db.PracticeAttempts.Add(new PracticeAttempt { UserId = "student-a", Label = "New fictional practice", Percentage = 60 }); await db.SaveChangesAsync();
        var older = (await owner.Index(cursor) as ViewResult)?.Model as PracticePage;
        Require(older is not null && older.Attempts.Count == 5 && !older.NextBeforeId.HasValue && older.Attempts.All(x => x.UserId == "student-a" && x.Id < cursor), "Older practice page shifted or leaked records.");
        var attempt = older!.Attempts[0];
        Require(await AsStudent(db, "student-b").Delete(attempt.Id, attempt.Revision, true) is NotFoundResult, "Another student deleted an older record.");
        Require(await owner.Delete(attempt.Id, attempt.Revision, true) is RedirectToActionResult && !await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == attempt.Id), "Owner could not delete an older record.");
        Require(await owner.Index(0) is BadRequestResult, "Invalid practice cursor was accepted.");
    }
}
static async Task PracticeRecordsAreOwnerScoped()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.PracticeAttempts.Add(new PracticeAttempt { UserId = "student-b", Label = "Other record", Percentage = 75 });
        await db.SaveChangesAsync();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var controller = new PracticeController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        var invalid = await controller.Create(new PracticeInput { Label = " ", Percentage = 101 });
        Require(invalid is ViewResult && await db.PracticeAttempts.CountAsync() == 1, "Invalid practice record was saved.");
        controller.ModelState.Clear();
        Require(await controller.Create(new PracticeInput { Label = " Example ", Percentage = 50 }) is RedirectToActionResult, "Practice record was not saved.");
        var result = await controller.Index() as ViewResult;
        var page = result?.Model as PracticePage;
        Require(page is not null && page.Attempts.Count == 1 && page.Attempts[0].UserId == "student-a" && page.Attempts[0].Label == "Example", "Practice records are not owner scoped.");
        Require(typeof(PracticeController).GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Student role declaration missing.");
        Require(Attribute.IsDefined(typeof(PracticeController).GetMethod("Create")!, typeof(ValidateAntiForgeryTokenAttribute)), "Antiforgery declaration missing.");
    }
}

static async Task PlanningStarterChecklist()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var controller = new PlanningController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        Require(await controller.AddStarterChecklist((PlanningCategory)999) is BadRequestResult, "Unsupported checklist was accepted.");
        Require(await db.PlanningEntries.CountAsync() == 0, "Unsupported category created records.");
        foreach (var category in Enum.GetValues<PlanningCategory>())
            Require(await controller.AddStarterChecklist(category) is RedirectToActionResult, "Checklist was not added.");
        var entries = await db.PlanningEntries.AsNoTracking().ToListAsync();
        Require(entries.Count == 15 && entries.All(x => x.UserId == "student-a" && x.Status == PlanningStatus.NotStarted) && Enum.GetValues<PlanningCategory>().All(category => entries.Count(x => x.Category == category) == 3), "Checklists were not scoped to their owner and categories.");
        Require(Attribute.IsDefined(typeof(PlanningController).GetMethod("AddStarterChecklist")!, typeof(ValidateAntiForgeryTokenAttribute)), "Antiforgery declaration missing.");
    }
}

static async Task BookingRequestActionNames()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var controller = Bookings(db, "student-a", AppRoles.Student);
        var get = controller.RequestSession("student-b") as ViewResult;
        Require(get?.ViewName == "Request" && get.Model is BookingInput { TutorUserId: "student-b" }, "GET did not retain the request view.");
        var invalid = await controller.RequestSession(new BookingInput { TutorUserId = "student-b", StartUtc = "invalid", DurationMinutes = 30 }) as ViewResult;
        Require(invalid?.ViewName == "Request", "Invalid POST did not retain the request view.");
        var getMethod = typeof(BookingsController).GetMethod("RequestSession", [typeof(string)])!;
        var postMethod = typeof(BookingsController).GetMethod("RequestSession", [typeof(BookingInput)])!;
        Require(getMethod.GetCustomAttributes(typeof(ActionNameAttribute), true).OfType<ActionNameAttribute>().Any(a => a.Name == "Request"), "GET route name changed.");
        Require(postMethod.GetCustomAttributes(typeof(ActionNameAttribute), true).OfType<ActionNameAttribute>().Any(a => a.Name == "Request"), "POST route name changed.");
        Require(Attribute.IsDefined(postMethod, typeof(ValidateAntiForgeryTokenAttribute)), "POST antiforgery declaration missing.");
    }
}

static async Task SopDraftPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        for (var i = 0; i < 105; i++) db.SopDrafts.Add(new SopDraft { UserId = "student-a", Title = $"Fictional draft {i}", Body = "Fictional text" });
        db.SopDrafts.Add(new SopDraft { UserId = "student-b", Title = "Other student's draft", Body = "Other fictional text" });
        await db.SaveChangesAsync();
        static SopController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new SopController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a");
        var first = (await owner.Index() as ViewResult)?.Model as SopDraftPage;
        Require(first is not null && first.Drafts.Count == 100 && first.NextBeforeId.HasValue && first.Drafts.All(x => x.Title != "Other student's draft"), "SOP page leaked or omitted drafts.");
        var cursor = first!.NextBeforeId!.Value;
        db.SopDrafts.Add(new SopDraft { UserId = "student-a", Title = "New fictional draft", Body = "New fictional text" }); await db.SaveChangesAsync();
        var older = (await owner.Index(cursor) as ViewResult)?.Model as SopDraftPage;
        Require(older is not null && older.Drafts.Count == 5 && !older.NextBeforeId.HasValue && older.Drafts.All(x => x.Id < cursor), "Older SOP page shifted or was inaccessible.");
        Require(typeof(SopDraftSummary).GetProperty("Body") is null, "SOP list model exposed draft bodies.");
        var old = older!.Drafts[0];
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = old.Id, TutorUserId = "student-b", Status = SopReviewStatus.Accepted }); await db.SaveChangesAsync();
        Require(await AsUser(db, "student-b").Delete(old.Id, old.Revision, true) is NotFoundResult, "Another user deleted an older draft.");
        Require(await owner.Delete(old.Id, old.Revision, true) is RedirectToActionResult && !await db.SopReviewRequests.AsNoTracking().AnyAsync(x => x.SopDraftId == old.Id), "Owner could not delete an older draft and its review history.");
        Require(await owner.Index(0) is BadRequestResult, "Invalid SOP cursor was accepted.");
    }
}
static async Task SopDraftOwnershipAndConcurrency()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        static SopController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new SopController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a");
        Require(await owner.Create(new SopDraftInput { Title = " Sample draft ", Body = "Fictional text" }) is RedirectToActionResult, "Draft was not created.");
        var draft = await db.SopDrafts.AsNoTracking().SingleAsync();
        Require(draft.UserId == "student-a" && draft.Revision == 1 && draft.Title == "Sample draft", "Owner or revision is incorrect.");
        var outsider = AsUser(db, "student-b");
        Require(await outsider.Edit(draft.Id) is NotFoundResult, "Another user could read the draft.");
        Require(await outsider.Edit(new SopDraftInput { Id = draft.Id, ExpectedRevision = 1, Title = "Changed" }) is NotFoundResult, "Another user could edit the draft.");
        Require(await owner.Edit(new SopDraftInput { Id = draft.Id, ExpectedRevision = 1, Title = "Updated", Body = "Revised fictional text" }) is RedirectToActionResult, "Owner update failed.");
        owner.ModelState.Clear();
        Require(await owner.Edit(new SopDraftInput { Id = draft.Id, ExpectedRevision = 1, Title = "Stale", Body = "Stale text" }) is ViewResult && !owner.ModelState.IsValid, "Stale edit was accepted.");
        var updated = await db.SopDrafts.AsNoTracking().SingleAsync();
        Require(updated.Title == "Updated" && updated.Revision == 2 && updated.Body == "Revised fictional text", "Stale edit changed the record.");
        Require(typeof(SopController).GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Student), "Student authorization declaration missing.");
        Require(Attribute.IsDefined(typeof(SopController).GetMethod("Edit", [typeof(SopDraftInput)])!, typeof(ValidateAntiForgeryTokenAttribute)), "Edit antiforgery declaration missing.");
    }
}

static async Task SopExportAndDeletion()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var draft = new SopDraft { UserId = "student-a", Title = "Sample title", Body = "Fictional text", Revision = 2 };
        db.SopDrafts.Add(draft);
        await db.SaveChangesAsync();
        static SopController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new SopController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a");
        var outsider = AsUser(db, "student-b");
        Require(await outsider.Download(draft.Id) is NotFoundResult, "Another user could download the draft.");
        Require(await outsider.Delete(draft.Id, 2, true) is NotFoundResult, "Another user could delete the draft.");
        var file = await owner.Download(draft.Id) as FileContentResult;
        Require(file is not null && file.FileDownloadName == "fictional-sop-draft.txt" && System.Text.Encoding.UTF8.GetString(file.FileContents) == "Sample title\n\nFictional text", "Unexpected export content or filename.");
        Require(await owner.Delete(draft.Id, 2, false) is BadRequestResult, "Deletion without confirmation was accepted.");
        Require(await owner.Delete(draft.Id, 1, true) is RedirectToActionResult && await db.SopDrafts.AsNoTracking().AnyAsync(x => x.Id == draft.Id), "Stale deletion removed the draft.");
        Require(await owner.Delete(draft.Id, 2, true) is RedirectToActionResult && !await db.SopDrafts.AsNoTracking().AnyAsync(x => x.Id == draft.Id), "Confirmed owner deletion failed.");
        Require(Attribute.IsDefined(typeof(SopController).GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Delete antiforgery declaration missing.");
    }
}

static async Task PracticeEditAndDelete()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var attempt = new PracticeAttempt { UserId = "student-a", Label = "Sample", Percentage = 50 };
        db.PracticeAttempts.Add(attempt); await db.SaveChangesAsync();
        static PracticeController AsUser(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new PracticeController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsUser(db, "student-a"); var outsider = AsUser(db, "student-b");
        Require(await outsider.Edit(attempt.Id) is NotFoundResult, "Another user could read the record.");
        Require(await outsider.Edit(new PracticeEditInput { Id = attempt.Id, Label = "Wrong", Percentage = 70, ExpectedRevision = 1 }) is NotFoundResult, "Another user could edit the record.");
        Require(await outsider.Delete(attempt.Id, 1, true) is NotFoundResult, "Another user could delete the record.");
        Require(await owner.Edit(new PracticeEditInput { Id = attempt.Id, Label = "Updated", Percentage = 70, ExpectedRevision = 1 }) is RedirectToActionResult, "Owner edit failed.");
        Require(await owner.Edit(new PracticeEditInput { Id = attempt.Id, Label = "Sample", Percentage = 50, ExpectedRevision = 2 }) is RedirectToActionResult, "Second edit failed.");
        owner.ModelState.Clear();
        Require(await owner.Edit(new PracticeEditInput { Id = attempt.Id, Label = "Stale", Percentage = 10, ExpectedRevision = 1 }) is ViewResult && !owner.ModelState.IsValid, "Stale edit was accepted after values returned to their original state.");
        owner.ModelState.Clear();
        Require(await owner.Delete(attempt.Id, 3, false) is BadRequestResult, "Deletion without confirmation was accepted.");
        Require(await owner.Delete(attempt.Id, 1, true) is RedirectToActionResult && await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == attempt.Id), "Stale deletion removed a record after values returned to their original state.");
        Require(await owner.Delete(attempt.Id, 3, true) is RedirectToActionResult && !await db.PracticeAttempts.AsNoTracking().AnyAsync(x => x.Id == attempt.Id), "Confirmed owner deletion failed.");
        Require(Attribute.IsDefined(typeof(PracticeController).GetMethod("Delete")!, typeof(ValidateAntiForgeryTokenAttribute)), "Deletion antiforgery declaration missing.");
    }
}

static async Task AdminAccountPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 105; i++)
            db.Users.Add(new ApplicationUser { Id = $"fixture-{i:D3}", UserName = $"fixture-{i:D3}@example.invalid", Email = "same-fictional@example.invalid" });
        db.Users.Add(new ApplicationUser { Id = "fixture-other", UserName = "fixture-other@example.invalid", Email = "other@example.invalid" });
        await db.SaveChangesAsync();
        var controller = new AdminController(db, null!, null!);
        var seen = new List<string>();
        string? after = null;
        for (var page = 0; page < 3; page++)
        {
            var view = await controller.Index("same-fictional", after) as ViewResult;
            var accounts = view?.Model as IReadOnlyList<AdminAccountRow>;
            Require(accounts is not null && accounts.Count == (page == 2 ? 5 : 50), "Account page size or search changed.");
            seen.AddRange(accounts!.Select(x => x.Id));
            after = controller.ViewBag.NextAfterId as string;
            Require((page < 2) == (after is not null), "Account page cursor is incorrect.");
        }
        Require(seen.Distinct().Count() == 105 && seen.SequenceEqual(seen.OrderBy(x => x, StringComparer.Ordinal)), "Account pages duplicated, missed or reordered users.");
        Require(await controller.Index(null, "") is BadRequestResult && await controller.Index(null, new string('x', 451)) is BadRequestResult, "Invalid account cursor was accepted.");
    }
}

static async Task AdminAuditPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        for (var i = 0; i < 105; i++) db.AdminAuditEntries.Add(new AdminAuditEntry { ActorUserId = "sample-actor", TargetUserId = "sample-target", Action = "Sample" });
        await db.SaveChangesAsync();
        var controller = new AdminController(db, null!, null!);
        var first = (await controller.Audit() as ViewResult)?.Model as AdminAuditPage;
        Require(first is not null && first.Entries.Count == 100 && first.NextBeforeId.HasValue, "First audit page is incorrect.");
        var second = (await controller.Audit(first!.NextBeforeId) as ViewResult)?.Model as AdminAuditPage;
        Require(second is not null && second.Entries.Count == 5 && !second.NextBeforeId.HasValue, "Second audit page is incorrect.");
        Require(await controller.Audit(0) is BadRequestResult, "Invalid cursor was accepted.");
        Require(typeof(AdminController).GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Any(a => a.Roles == AppRoles.Admin), "Admin role declaration missing.");
    }
}

static async Task SopTutorInboxPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.TutorProfiles.AddRange(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor B" }, new TutorProfile { UserId = "student-c", DisplayName = "Fictional tutor C" });
        var draft = new SopDraft { UserId = "student-a", Title = "Fictional draft", Body = "Private fictional body" };
        db.SopDrafts.Add(draft); await db.SaveChangesAsync();
        var pending = new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Pending };
        db.SopReviewRequests.Add(pending); await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Completed });
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Revoked });
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-c", Status = SopReviewStatus.Completed });
        await db.SaveChangesAsync();
        static SopReviewsController AsTutor(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Tutor)], "test")) };
            return new SopReviewsController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsTutor(db, "student-b");
        var first = (await owner.Inbox() as ViewResult)?.Model as SopReviewInboxPage;
        Require(first is not null && first.Requests.Count == 100 && first.NextBeforeId.HasValue && first.Requests.All(x => x.Status == SopReviewStatus.Completed), "Tutor inbox leaked or omitted requests.");
        var cursor = first!.NextBeforeId!.Value;
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Completed }); await db.SaveChangesAsync();
        var older = (await owner.Inbox(cursor) as ViewResult)?.Model as SopReviewInboxPage;
        Require(older is not null && older.Requests.Count == 6 && !older.NextBeforeId.HasValue && older.Requests.Any(x => x.Id == pending.Id) && older.Requests.All(x => x.Id < cursor && x.Status != SopReviewStatus.Revoked), "Older tutor inbox page was incorrect.");
        var other = (await AsTutor(db, "student-c").Inbox() as ViewResult)?.Model as SopReviewInboxPage;
        Require(other is not null && other.Requests.Count == 1 && other.Requests.All(x => x.Id != pending.Id), "Another tutor's inbox was exposed.");
        Require(await owner.Inbox(0) is BadRequestResult, "Invalid tutor inbox cursor was accepted.");
        Require(await owner.Respond(pending.Id, SopReviewStatus.Declined) is RedirectToActionResult && (await db.SopReviewRequests.AsNoTracking().SingleAsync(x => x.Id == pending.Id)).Status == SopReviewStatus.Declined, "Tutor could not respond to older request.");
        Require(typeof(SopReviewInboxItem).GetProperty("Body") is null, "Inbox item exposed the draft body.");
    }
}
static async Task SopTutorPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.Roles.Add(new IdentityRole { Id = "tutor-role", Name = AppRoles.Tutor, NormalizedName = "TUTOR" });
        for (var i = 0; i < 105; i++)
        {
            var id = $"tutor-{i:D3}";
            db.Users.Add(new ApplicationUser { Id = id, UserName = id + "@example.invalid", EmailConfirmed = true });
            db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = "tutor-role" });
            db.TutorProfiles.Add(new TutorProfile { UserId = id, DisplayName = "Fictional tutor", IsDiscoverable = true });
        }
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Hidden tutor", IsDiscoverable = false });
        var draft = new SopDraft { UserId = "student-a", Title = "Fictional draft", Body = "Fictional text" };
        db.SopDrafts.Add(draft); await db.SaveChangesAsync();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var controller = new SopReviewsController(db) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        var first = (await controller.Share(draft.Id) as ViewResult)?.Model as SopReviewSharePage;
        Require(first is not null && first.Tutors.Count == 100 && first.NextTutorAfter is not null && first.Tutors.All(x => x.IsDiscoverable), "First tutor page was incorrect.");
        var older = (await controller.Share(draft.Id, tutorAfter: first!.NextTutorAfter) as ViewResult)?.Model as SopReviewSharePage;
        Require(older is not null && older.Tutors.Count == 5 && older.NextTutorAfter is null && older.Tutors.All(x => !first.Tutors.Any(y => y.UserId == x.UserId)), "Later tutors were unavailable or duplicated.");
        var searched = (await controller.Share(draft.Id, tutorQuery: "Hidden") as ViewResult)?.Model as SopReviewSharePage;
        Require(searched is not null && searched.Tutors.Count == 0, "Hidden profile leaked through tutor search.");
        Require(await controller.Share(draft.Id, tutorAfter: " ") is BadRequestResult && await controller.Share(draft.Id, tutorQuery: new string('x', 101)) is BadRequestResult, "Invalid tutor cursor or query was accepted.");
        var target = older!.Tutors[0].UserId;
        await db.TutorProfiles.Where(x => x.UserId == target).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDiscoverable, false));
        Require(await controller.Invite(draft.Id, target) is NotFoundResult, "A tutor hidden after listing could be invited.");
    }
}
static async Task SopReviewHistoryPagination()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor" });
        var draft = new SopDraft { UserId = "student-a", Title = "Fictional draft", Body = "Fictional content" };
        var foreignDraft = new SopDraft { UserId = "student-b", Title = "Another fictional draft", Body = "Fictional content" };
        db.SopDrafts.AddRange(draft, foreignDraft); await db.SaveChangesAsync();
        var accepted = new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Accepted };
        db.SopReviewRequests.Add(accepted); await db.SaveChangesAsync();
        for (var i = 0; i < 105; i++) db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Revoked });
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = foreignDraft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Revoked });
        await db.SaveChangesAsync();
        static SopReviewsController AsStudent(ApplicationDbContext database, string id)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
            return new SopReviewsController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var owner = AsStudent(db, "student-a");
        var first = (await owner.Share(draft.Id) as ViewResult)?.Model as SopReviewSharePage;
        Require(first is not null && first.Requests.Count == 100 && first.NextBeforeId.HasValue && first.Requests.All(x => x.SopDraftId == draft.Id), "Latest review page was incorrect or leaked another draft.");
        var cursor = first!.NextBeforeId!.Value;
        db.SopReviewRequests.Add(new SopReviewRequest { SopDraftId = draft.Id, TutorUserId = "student-b", Status = SopReviewStatus.Revoked }); await db.SaveChangesAsync();
        var older = (await owner.Share(draft.Id, cursor) as ViewResult)?.Model as SopReviewSharePage;
        Require(older is not null && older.Requests.Count == 6 && !older.NextBeforeId.HasValue && older.Requests.Any(x => x.Id == accepted.Id) && older.Requests.All(x => x.Id < cursor && x.SopDraftId == draft.Id), "Old review request was inaccessible or page shifted.");
        Require(await AsStudent(db, "student-b").Share(draft.Id, cursor) is NotFoundResult, "Another user accessed review history.");
        Require(await owner.Share(draft.Id, 0) is BadRequestResult, "Invalid review cursor was accepted.");
        Require(await AsStudent(db, "student-b").Revoke(accepted.Id) is NotFoundResult, "Another user revoked review access.");
        Require(await owner.Revoke(accepted.Id) is RedirectToActionResult && (await db.SopReviewRequests.AsNoTracking().SingleAsync(x => x.Id == accepted.Id)).Status == SopReviewStatus.Revoked, "Owner could not revoke older request.");
    }
}
static async Task SopReviewConsentAndRevision()
{
    var (connection, db) = await Setup();
    await using (connection) await using (db)
    {
        var tutorUser = await db.Users.SingleAsync(x => x.Id == "student-b"); tutorUser.EmailConfirmed = true;
        db.Users.Add(new ApplicationUser { Id = "student-c", UserName = "c@example.invalid" });
        db.Roles.Add(new IdentityRole { Id = "role-tutor", Name = AppRoles.Tutor, NormalizedName = AppRoles.Tutor.ToUpperInvariant() });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "student-b", RoleId = "role-tutor" });
        db.TutorProfiles.Add(new TutorProfile { UserId = "student-b", DisplayName = "Fictional tutor", IsDiscoverable = true });
        var draft = new SopDraft { UserId = "student-a", Title = "Sample", Body = "Fictional draft" };
        db.SopDrafts.Add(draft); await db.SaveChangesAsync();
        static SopReviewsController AsUser(ApplicationDbContext database, string id, string role)
        {
            var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test")) };
            return new SopReviewsController(database) { ControllerContext = new ControllerContext { HttpContext = context }, TempData = new TempDataDictionary(context, new MemoryTempDataProvider()) };
        }
        var student = AsUser(db, "student-a", AppRoles.Student);
        var outsider = AsUser(db, "student-c", AppRoles.Student);
        var tutor = AsUser(db, "student-b", AppRoles.Tutor);
        Require(await outsider.Invite(draft.Id, "student-b") is NotFoundResult, "Outsider could invite a tutor to someone else's draft.");
        Require(await student.Invite(draft.Id, "student-b") is RedirectToActionResult, "Review invitation failed.");
        Require(await student.Invite(draft.Id, "student-b") is RedirectToActionResult && await db.SopReviewRequests.AsNoTracking().CountAsync() == 1, "Duplicate invitation was not handled.");
        var review = await db.SopReviewRequests.AsNoTracking().SingleAsync();
        Require(await tutor.Review(review.Id) is NotFoundResult, "Pending request exposed the draft body.");
        Require(await outsider.Revoke(review.Id) is NotFoundResult, "Outsider could revoke the request.");
        Require(await tutor.Respond(review.Id, SopReviewStatus.Accepted) is RedirectToActionResult, "Tutor acceptance failed.");
        Require(await tutor.Review(review.Id) is ViewResult, "Accepted reviewer could not open the draft.");
        Require(await student.Revoke(review.Id) is RedirectToActionResult && await tutor.Review(review.Id) is NotFoundResult, "Revoked active access remained available.");
        Require(await student.Invite(draft.Id, "student-b") is RedirectToActionResult, "Re-invitation after revocation failed.");
        review = await db.SopReviewRequests.AsNoTracking().OrderByDescending(x => x.Id).FirstAsync();
        Require(await tutor.Respond(review.Id, SopReviewStatus.Accepted) is RedirectToActionResult, "Second acceptance failed.");
        await db.SopDrafts.Where(x => x.Id == draft.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Revision, 2).SetProperty(x => x.Body, "Revised fictional draft"));
        var stale = await tutor.SubmitFeedback(new SopReviewFeedbackInput { Id = review.Id, ExpectedRevision = 1, Feedback = "Old feedback" });
        Require(stale is ViewResult && !tutor.ModelState.IsValid, "Stale feedback was accepted.");
        tutor.ModelState.Clear();
        Require(await tutor.SubmitFeedback(new SopReviewFeedbackInput { Id = review.Id, ExpectedRevision = 2, Feedback = "Fictional feedback" }) is RedirectToActionResult, "Feedback submission failed.");
        var completed = await db.SopReviewRequests.AsNoTracking().SingleAsync(x => x.Id == review.Id);
        Require(completed.Status == SopReviewStatus.Completed && completed.ReviewedRevision == 2 && completed.Feedback == "Fictional feedback", "Feedback or revision was incorrect.");
        Require(await student.Revoke(review.Id) is RedirectToActionResult && await tutor.Review(review.Id) is NotFoundResult, "Revoked access remained available.");
        var sopContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "student-a"), new Claim(ClaimTypes.Role, AppRoles.Student)], "test")) };
        var sop = new SopController(db) { ControllerContext = new ControllerContext { HttpContext = sopContext }, TempData = new TempDataDictionary(sopContext, new MemoryTempDataProvider()) };
        Require(await sop.Delete(draft.Id, 2, true) is RedirectToActionResult && !await db.SopReviewRequests.AsNoTracking().AnyAsync(), "Draft deletion did not remove its review history.");
        Require(Attribute.IsDefined(typeof(SopReviewsController).GetMethod("SubmitFeedback")!, typeof(ValidateAntiForgeryTokenAttribute)), "Feedback antiforgery declaration missing.");
    }
}

sealed class MemoryTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

// A synthetic in-memory handler: no provider or network is contacted.
sealed class SyntheticValidationHandler : HttpMessageHandler
{
    public string Body { get; set; } = "";
    public System.Net.HttpStatusCode StatusCode { get; set; } = System.Net.HttpStatusCode.OK;
    public string? LastHost { get; private set; }
    public string? LastPath { get; private set; }
    public int Calls { get; private set; }
    public Func<Task>? BeforeResponse { get; set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        LastHost = request.RequestUri?.Host;
        LastPath = request.RequestUri?.AbsolutePath;
        if (BeforeResponse is not null) await BeforeResponse();
        return new HttpResponseMessage(StatusCode) { Content = new StringContent(Body) };
    }
}

// Only synthetic response data and selected non-secret fields; no network calls.
sealed class SyntheticSessionHandler : HttpMessageHandler
{
    public string Body { get; set; } = "";
    public System.Net.HttpStatusCode StatusCode { get; set; } = System.Net.HttpStatusCode.OK;
    public string? Host { get; private set; }
    public string? Path { get; private set; }
    public string? Method { get; private set; }
    public string? Amount { get; private set; }
    public string? Currency { get; private set; }
    public string? Callback { get; private set; }
    public int Calls { get; private set; }
    public bool ThrowTimeout { get; set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++; Host = request.RequestUri?.Host; Path = request.RequestUri?.AbsolutePath; Method = request.Method.Method;
        if (ThrowTimeout) throw new OperationCanceledException("synthetic timeout");
        var encoded = await request.Content!.ReadAsStringAsync(cancellationToken);
        var fields = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery("?" + encoded);
        Amount = fields["total_amount"].ToString(); Currency = fields["currency"].ToString(); Callback = fields["ipn_url"].ToString();
        return new HttpResponseMessage(StatusCode) { Content = new StringContent(Body) };
    }
}
