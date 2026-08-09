using System.ComponentModel.DataAnnotations;
using VSBians.API.Enums;

namespace VSBians.API.DTOs.Assignment;

// ─── Assignment Requests ───────────────────────────────────────────────────────

public class CreateAssignmentRequest
{
    [Required][MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required][MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public DateTime DueDate { get; set; }

    [Range(1, 1000)]
    public int MaximumMarks { get; set; } = 100;

    public List<Guid> TargetTagIds { get; set; } = new();
    public MatchingMode MatchingMode { get; set; } = MatchingMode.All;
    public Guid? TargetDepartmentId { get; set; }
    public int? TargetYear { get; set; }

    [MaxLength(10)]
    public string? TargetSection { get; set; }

    public bool AllowResubmission { get; set; } = false;
}

public class UpdateAssignmentRequest
{
    [MaxLength(300)] public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public int? MaximumMarks { get; set; }
    public bool? AllowResubmission { get; set; }
    public AssignmentStatus? Status { get; set; }
}

// ─── Submission Requests ──────────────────────────────────────────────────────

public class SubmitAssignmentRequest
{
    [Required]
    [MaxLength(2048)]
    public string GoogleDriveUrl { get; set; } = string.Empty;
}

public class GradeSubmissionRequest
{
    [Range(0, 1000)]
    public decimal Marks { get; set; }

    [MaxLength(2000)]
    public string? Feedback { get; set; }
}

// ─── Assignment Responses ─────────────────────────────────────────────────────

public class AssignmentDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int MaximumMarks { get; set; }
    public string MatchingMode { get; set; } = string.Empty;
    public bool AllowResubmission { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> TargetTagNames { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public bool IsOverdue => DateTime.UtcNow > DueDate;
    // Populated per-student when applicable
    public SubmissionDto? MySubmission { get; set; }
}

// ─── Submission Responses ─────────────────────────────────────────────────────

public class SubmissionDto
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public string AssignmentTitle { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public string GoogleDriveUrl { get; set; } = string.Empty;
    public string? GoogleDriveId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Marks { get; set; }
    public string? TeacherFeedback { get; set; }
    public DateTime? GradedAt { get; set; }
    // Google Drive open/preview URLs
    public string ViewUrl { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
}
