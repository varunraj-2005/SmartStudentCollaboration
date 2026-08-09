using VSBians.API.Entities.Base;
using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A college announcement created by a Teacher or Admin.
/// Uses tag-based targeting to deliver personalized notifications to relevant students only.
/// </summary>
public class Announcement : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public AnnouncementCategory Category { get; set; } = AnnouncementCategory.General;

    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    public DateTime? ExpiryDate { get; set; }
    public Priority Priority { get; set; } = Priority.Medium;

    /// <summary>Whether the student needs to take an action (e.g. register, submit).</summary>
    public bool ActionRequired { get; set; }
    public DateTime? Deadline { get; set; }

    /// <summary>ALL = student must have all target tags. ANY = student needs any one tag.</summary>
    public MatchingMode MatchingMode { get; set; } = MatchingMode.All;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<AnnouncementTag> AnnouncementTags { get; set; } = new List<AnnouncementTag>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
