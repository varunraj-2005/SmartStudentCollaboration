using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// A label that can be assigned to students for targeted communication.
/// Examples: PLACEMENT_WILLING, FINAL_YEAR, IT_STUDENT, JAVA_INTERESTED.
/// Tag Name must be unique.
/// </summary>
public class Tag : BaseEntity
{
    /// <summary>Unique tag name in UPPER_SNAKE_CASE. e.g. PLACEMENT_WILLING</summary>
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>User (Admin/Teacher) who created this tag.</summary>
    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<StudentTag> StudentTags { get; set; } = new List<StudentTag>();
    public ICollection<AnnouncementTag> AnnouncementTags { get; set; } = new List<AnnouncementTag>();
    public ICollection<EventTag> EventTags { get; set; } = new List<EventTag>();
    public ICollection<AssignmentTag> AssignmentTags { get; set; } = new List<AssignmentTag>();
    public ICollection<PlacementTag> PlacementTags { get; set; } = new List<PlacementTag>();
    public ICollection<TagAudit> TagAudits { get; set; } = new List<TagAudit>();
}
