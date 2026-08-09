using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// Junction entity linking a student to a tag.
/// Composite unique constraint: (StudentId, TagId) — no duplicate assignments.
/// </summary>
public class StudentTag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The User (Admin/Teacher) who assigned this tag. Null if system-assigned.</summary>
    public Guid? AssignedBy { get; set; }
    public User? AssignedByUser { get; set; }

    /// <summary>How this tag was assigned: Manual, ExcelImport, System, AI.</summary>
    public TagSource Source { get; set; } = TagSource.Manual;
}
