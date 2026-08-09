using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A student's submission for an assignment via Google Drive URL.
/// Status is determined server-side by comparing SubmittedAt to Assignment.DueDate.
/// Composite unique constraint: (AssignmentId, StudentId) unless resubmission is allowed.
/// </summary>
public class AssignmentSubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    /// <summary>Original Google Drive / Docs / Sheets / Slides URL provided by student.</summary>
    public string GoogleDriveUrl { get; set; } = string.Empty;

    /// <summary>Extracted resource ID from the Google Drive URL.</summary>
    public string? GoogleDriveId { get; set; }

    /// <summary>Type of Google Drive resource detected from the URL.</summary>
    public ResourceType ResourceType { get; set; } = ResourceType.Unknown;

    /// <summary>Server UTC timestamp. Never trust client-provided time.</summary>
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;

    public decimal? Marks { get; set; }
    public string? TeacherFeedback { get; set; }
    public DateTime? GradedAt { get; set; }

    /// <summary>Teacher who graded the submission.</summary>
    public Guid? GradedBy { get; set; }
    public User? GradedByUser { get; set; }
}
