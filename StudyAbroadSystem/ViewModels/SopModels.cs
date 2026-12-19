using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.ViewModels;

public sealed class SopDraftSummary
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public int Revision { get; init; }
}
public sealed class SopDraftPage
{
    public IReadOnlyList<SopDraftSummary> Drafts { get; init; } = Array.Empty<SopDraftSummary>();
    public int? BeforeId { get; init; }
    public int? NextBeforeId { get; init; }
}
public class SopDraftInput
{
    public int Id { get; set; }
    public int ExpectedRevision { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [StringLength(10000)] public string? Body { get; set; }
}
