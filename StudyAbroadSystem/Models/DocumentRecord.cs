using System.ComponentModel.DataAnnotations;
namespace StudyAbroadSystem.Models;

// Metadata only: no document file, upload, link or external verification is stored.
public enum DocumentRecordStatus { ToPrepare = 1, Ready = 2, Submitted = 3 }
public class DocumentRecord
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(100)] public string Label { get; set; } = "";
    [Required, MaxLength(80)] public string Kind { get; set; } = "";
    public DateOnly? ExpiryDate { get; set; }
    public DocumentRecordStatus Status { get; set; } = DocumentRecordStatus.ToPrepare;
    public int Revision { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
