namespace VSBians.API.Entities;

/// <summary>
/// Junction: which tags an announcement targets.
/// Composite PK: (AnnouncementId, TagId).
/// </summary>
public class AnnouncementTag
{
    public Guid AnnouncementId { get; set; }
    public Announcement Announcement { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
