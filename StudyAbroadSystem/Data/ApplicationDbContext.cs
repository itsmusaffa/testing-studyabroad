using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<University> Universities => Set<University>();
    public DbSet<Programme> Programmes => Set<Programme>();
    public DbSet<Scholarship> Scholarships => Set<Scholarship>();
    public DbSet<Mentor> Mentors => Set<Mentor>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<UniversityShortlistEntry> UniversityShortlistEntries => Set<UniversityShortlistEntry>();
    public DbSet<PlanningEntry> PlanningEntries => Set<PlanningEntry>();
    public DbSet<PracticeAttempt> PracticeAttempts => Set<PracticeAttempt>();
    public DbSet<SopDraft> SopDrafts => Set<SopDraft>();
    public DbSet<SopReviewRequest> SopReviewRequests => Set<SopReviewRequest>();
    public DbSet<ApplicationRecord> ApplicationRecords => Set<ApplicationRecord>();
    public DbSet<DocumentRecord> DocumentRecords => Set<DocumentRecord>();
    public DbSet<AlumniProfile> AlumniProfiles => Set<AlumniProfile>();
    public DbSet<AlumniExperience> AlumniExperiences => Set<AlumniExperience>();
    public DbSet<ConnectRequest> ConnectRequests => Set<ConnectRequest>();
    public DbSet<ConnectionMessage> ConnectionMessages => Set<ConnectionMessage>();
    public DbSet<AdminAuditEntry> AdminAuditEntries => Set<AdminAuditEntry>();
    public DbSet<TutorProfile> TutorProfiles => Set<TutorProfile>();
    public DbSet<TutorRateDecision> TutorRateDecisions => Set<TutorRateDecision>();
    public DbSet<SandboxPriceSnapshot> SandboxPriceSnapshots => Set<SandboxPriceSnapshot>();
    public DbSet<SandboxPaymentIntent> SandboxPaymentIntents => Set<SandboxPaymentIntent>();
    public DbSet<SandboxValidationEvidence> SandboxValidationEvidence => Set<SandboxValidationEvidence>();
    public DbSet<BookingRequest> BookingRequests => Set<BookingRequest>();
    public DbSet<BookingMessage> BookingMessages => Set<BookingMessage>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<StudentProfile>(entity =>
        {
            entity.HasKey(x => x.UserId);
            entity.HasOne(x => x.User).WithOne().HasForeignKey<StudentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PreferredCountry).WithMany().HasForeignKey(x => x.PreferredCountryId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_StudentProfiles_DisplayName", "length(trim([DisplayName])) BETWEEN 1 AND 100");
                t.HasCheckConstraint("CK_StudentProfiles_Subject", "[SubjectInterest] IS NULL OR length(trim([SubjectInterest])) BETWEEN 1 AND 100");
                t.HasCheckConstraint("CK_StudentProfiles_StudyLevel", "[StudyLevel] IS NULL OR [StudyLevel] IN ('Undergraduate', 'Masters', 'Doctoral', 'Undecided')");
                t.HasCheckConstraint("CK_StudentProfiles_ProfileKey", "length([ProfileKey]) = 32 AND [ProfileKey] NOT GLOB '*[^0-9a-f]*'");
                t.HasCheckConstraint("CK_StudentProfiles_Revision", "[Revision] BETWEEN 1 AND 2147483647");
            });
        });
        builder.Entity<UniversityShortlistEntry>(entity =>
        {
            entity.HasIndex(x => new { x.UserId, x.UniversityId }).IsUnique();
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.University).WithMany().HasForeignKey(x => x.UniversityId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SopReviewRequest>(entity =>
        {
            entity.HasOne(x => x.Draft).WithMany().HasForeignKey(x => x.SopDraftId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Tutor).WithMany().HasForeignKey(x => x.TutorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.SopDraftId, x.TutorUserId }).IsUnique().HasFilter("[Status] IN (1, 2)");
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SopReview_Status", "[Status] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_SopReview_Feedback", "[Feedback] IS NULL OR length(trim([Feedback])) BETWEEN 1 AND 3000");
                t.HasCheckConstraint("CK_SopReview_ReviewedRevision", "[ReviewedRevision] IS NULL OR [ReviewedRevision] >= 1");
            });
        });
        builder.Entity<SopDraft>(entity =>
        {
            entity.HasIndex(x => x.UserId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SopDraft_Title", "length(trim([Title])) BETWEEN 1 AND 150");
                t.HasCheckConstraint("CK_SopDraft_Body", "length([Body]) <= 10000");
                t.HasCheckConstraint("CK_SopDraft_Revision", "[Revision] >= 1");
            });
        });
        builder.Entity<PracticeAttempt>(entity =>
        {
            entity.HasIndex(x => x.UserId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PracticeAttempt_Label", "length(trim([Label])) BETWEEN 1 AND 100");
                t.HasCheckConstraint("CK_PracticeAttempt_Percentage", "[Percentage] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_PracticeAttempt_Revision", "[Revision] >= 1");
            });
        });
        builder.Entity<PlanningEntry>(entity =>
        {
            entity.HasIndex(x => x.UserId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PlanningEntry_Title", "length(trim([Title])) BETWEEN 1 AND 150");
                t.HasCheckConstraint("CK_PlanningEntry_Notes", "[Notes] IS NULL OR length([Notes]) <= 1000");
                t.HasCheckConstraint("CK_PlanningEntry_Category", "[Category] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_PlanningEntry_Status", "[Status] BETWEEN 1 AND 3");
            });
        });
        builder.Entity<ApplicationRecord>(entity =>
        {
            entity.HasIndex(x => x.UserId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.University).WithMany().HasForeignKey(x => x.UniversityId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_ApplicationRecord_ProgrammeDescription", "length(trim([ProgrammeDescription])) BETWEEN 1 AND 150");
                t.HasCheckConstraint("CK_ApplicationRecord_Status", "[Status] BETWEEN 1 AND 4");
            });
        });
        builder.Entity<DocumentRecord>(entity =>
        {
            entity.HasIndex(x => x.UserId);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_DocumentRecord_Label", "length(trim([Label])) BETWEEN 1 AND 100");
                t.HasCheckConstraint("CK_DocumentRecord_Kind", "length(trim([Kind])) BETWEEN 1 AND 80");
                t.HasCheckConstraint("CK_DocumentRecord_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_DocumentRecord_Revision", "[Revision] >= 1");
            });
        });
        builder.Entity<AlumniProfile>(entity =>
        {
            entity.HasKey(x => x.UserId);
            entity.HasOne(x => x.User).WithOne().HasForeignKey<AlumniProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t => t.HasCheckConstraint("CK_AlumniProfile_DisplayName", "length(trim([DisplayName])) BETWEEN 1 AND 100"));
        });
        builder.Entity<AlumniExperience>(entity =>
        {
            entity.HasIndex(x => x.AuthorUserId);
            entity.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_AlumniExperience_Title", "length(trim([Title])) BETWEEN 1 AND 150");
                t.HasCheckConstraint("CK_AlumniExperience_Body", "length(trim([Body])) BETWEEN 1 AND 3000");
            });
        });
        builder.Entity<ConnectRequest>(entity =>
        {
            entity.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Alumni).WithMany().HasForeignKey(x => x.AlumniUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.StudentUserId, x.AlumniUserId }).IsUnique().HasFilter("[Status] IN (1, 2)");
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_ConnectRequest_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_ConnectRequest_DifferentUsers", "[StudentUserId] <> [AlumniUserId]");
            });
        });
        builder.Entity<ConnectionMessage>(entity =>
        {
            entity.HasOne(x => x.Connection).WithMany().HasForeignKey(x => x.ConnectRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.ConnectRequestId, x.Id });
            entity.ToTable(t => t.HasCheckConstraint("CK_ConnectionMessage_Body", "length(trim([Body])) BETWEEN 1 AND 2000"));
        });
        builder.Entity<AdminAuditEntry>(entity =>
        {
            entity.HasIndex(x => x.ActorUserId);
            entity.HasIndex(x => x.TargetUserId);
        });
        builder.Entity<TutorProfile>(entity =>
        {
            entity.HasKey(x => x.UserId);
            entity.HasOne(x => x.User).WithOne().HasForeignKey<TutorProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TutorProfile_DisplayName", "length(trim([DisplayName])) BETWEEN 1 AND 100");
                t.HasCheckConstraint("CK_TutorProfile_Rate", "[HourlyRateBdt] IS NULL OR [HourlyRateBdt] >= 0");
            });
        });
        builder.Entity<TutorRateDecision>(entity =>
        {
            entity.HasOne(x => x.Tutor).WithMany().HasForeignKey(x => x.TutorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.TutorUserId, x.Id });
            entity.ToTable(t => t.HasCheckConstraint("CK_TutorRateDecision_Rate", "[HourlyRateBdt] IS NULL OR [HourlyRateBdt] BETWEEN 1 AND 1000000"));
        });
        builder.Entity<SandboxPriceSnapshot>(entity =>
        {
            entity.HasIndex(x => x.SnapshotKey).IsUnique();
            entity.HasIndex(x => new { x.BookingRequestId, x.Id });
            entity.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.RateDecision).WithMany().HasForeignKey(x => x.TutorRateDecisionId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SandboxSnapshot_Key", "length([SnapshotKey]) = 32");
                t.HasCheckConstraint("CK_SandboxSnapshot_BookingVersion", "[BookingVersion] BETWEEN 1 AND 2147483647");
                t.HasCheckConstraint("CK_SandboxSnapshot_Duration", "[DurationMinutes] BETWEEN 1 AND 1440");
                t.HasCheckConstraint("CK_SandboxSnapshot_Rate", "[HourlyRateBdt] BETWEEN 1 AND 1000000");
                t.HasCheckConstraint("CK_SandboxSnapshot_Amount", "[AmountPaisa] BETWEEN 1000 AND 50000000");
            });
        });
        builder.Entity<SandboxPaymentIntent>(entity =>
        {
            entity.HasIndex(x => x.BookingRequestId).IsUnique();
            entity.HasIndex(x => x.TransactionId).IsUnique();
            entity.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Snapshot).WithMany().HasForeignKey(x => x.SandboxPriceSnapshotId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t => t.HasCheckConstraint("CK_SandboxIntent_TransactionId", "length([TransactionId]) BETWEEN 1 AND 30"));
        });
        builder.Entity<SandboxValidationEvidence>(entity =>
        {
            entity.HasIndex(x => x.SandboxPaymentIntentId).IsUnique();
            entity.HasIndex(x => x.ValidationId).IsUnique();
            entity.HasOne(x => x.Intent).WithMany().HasForeignKey(x => x.SandboxPaymentIntentId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t => t.HasCheckConstraint("CK_SandboxEvidence_ValidationId", "length([ValidationId]) BETWEEN 1 AND 50"));
        });
        builder.Entity<BookingRequest>(entity =>
        {
            entity.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Tutor).WithMany().HasForeignKey(x => x.TutorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.TutorUserId, x.Status, x.StartUnixSeconds });
            entity.HasIndex(x => x.StudentUserId);
            entity.Property(x => x.ConversationVersion).HasDefaultValue(1);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Booking_ConversationVersion", "[ConversationVersion] BETWEEN 1 AND 2147483647");
                t.HasCheckConstraint("CK_Booking_Status", "[Status] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_Booking_Duration", "[DurationMinutes] BETWEEN 1 AND 1440");
                t.HasCheckConstraint("CK_Booking_DifferentUsers", "[StudentUserId] <> [TutorUserId]");
            });
        });
        builder.Entity<BookingMessage>(entity =>
        {
            entity.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.BookingRequestId, x.Id });
            entity.HasIndex(x => new { x.SenderUserId, x.Id });
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BookingMessage_Body", "length(trim([Body])) BETWEEN 1 AND 2000");
                t.HasCheckConstraint("CK_BookingMessage_ConversationVersion", "[ConversationVersion] BETWEEN 1 AND 2147483647");
            });
        });
        builder.Entity<UserNotification>(entity =>
        {
            entity.HasIndex(x => new { x.RecipientUserId, x.IsRead });
            entity.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_UserNotification_Message", "length(trim([Message])) BETWEEN 1 AND 200");
                t.HasCheckConstraint("CK_UserNotification_Target", "[Target] BETWEEN 1 AND 5");
            });
        });
        builder.Entity<Country>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<University>().HasOne(x => x.Country).WithMany(x => x.Universities).HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Programme>().HasOne(x => x.University).WithMany(x => x.Programmes).HasForeignKey(x => x.UniversityId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Scholarship>().HasOne(x => x.University).WithMany(x => x.Scholarships).HasForeignKey(x => x.UniversityId).OnDelete(DeleteBehavior.Restrict);
    }
}
