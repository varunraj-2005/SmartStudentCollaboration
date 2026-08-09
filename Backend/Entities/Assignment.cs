using VSBians.API.Entities.Base;
using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// An academic assignment created by a Teacher or Admin.
/// Targeted to relevant students via tags and/or dept/year/section filters.
/// Submissions are via Google Drive URLs only.
/// </summary>
public class Assignment : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;

    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    public DateTime DueDate { get; set; }
    public int MaximumMarks { get; set; } = 100;

    // Optional demographic filters (supplemental to tags)
    public Guid? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }
    public int? TargetYear { get; set; }
    public string? TargetSection { get; set; }

    public MatchingMode MatchingMode { get; set; } = MatchingMode.All;

    public bool AllowResubmission { get; set; } = false;
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Published;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<AssignmentTag> AssignmentTags { get; set; } = new List<AssignmentTag>();
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}
