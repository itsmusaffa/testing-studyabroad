using System.ComponentModel.DataAnnotations;

namespace StudyAbroadSystem.ViewModels;

public class SopDraftInput
{
    public int Id { get; set; }
    public int ExpectedRevision { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [StringLength(10000)] public string? Body { get; set; }
}
