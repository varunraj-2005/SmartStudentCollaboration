using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// Full audit trail for every tag assignment and removal.
/// Answers: who assigned/removed which tag from which student, when, and how.
/// </summary>
public class TagAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    /// <summary>Was the tag assigned or removed?</summary>
    public TagAuditAction Action { get; set; }

    /// <summary>The User who performed the action.</summary>
    public Guid PerformedBy { get; set; }
    public User PerformedByUser { get; set; } = null!;

    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;

    public TagSource Source { get; set; }

    public string? Notes { get; set; }
}
