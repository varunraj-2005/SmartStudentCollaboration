using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A personal task belonging to a student.
/// May be auto-generated from assignments/events or created manually by the student.
/// </summary>
public class StudentTask
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Where this task originated.</summary>
    public TaskSourceType SourceType { get; set; } = TaskSourceType.Manual;

    /// <summary>ID of the source entity (AssignmentId, EventId, etc.). Null for manual tasks.</summary>
    public Guid? SourceId { get; set; }

    public DateTime? DueDate { get; set; }
    public Priority Priority { get; set; } = Priority.Medium;
    public StudentTaskStatus Status { get; set; } = StudentTaskStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
