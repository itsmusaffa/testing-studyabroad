using System.ComponentModel.DataAnnotations;
using StudyAbroadSystem.Models;
namespace StudyAbroadSystem.ViewModels;
public class DocumentInput
{
    public int Id { get; set; }
    public int ExpectedRevision { get; set; }
    [Required, StringLength(100)] public string Label { get; set; } = "";
    [Required, StringLength(80)] public string Kind { get; set; } = "";
    [DataType(DataType.Date)] public DateOnly? ExpiryDate { get; set; }
    [Required] public DocumentRecordStatus? Status { get; set; }
}
public class DocumentPage
{
    public DocumentInput Input { get; init; } = new();
    public IReadOnlyList<DocumentRecord> Records { get; init; } = Array.Empty<DocumentRecord>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
