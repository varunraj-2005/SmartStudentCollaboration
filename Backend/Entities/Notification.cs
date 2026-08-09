using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A personalized in-app notification delivered to a specific user.
/// Generated automatically when an announcement targets a student via tags.
/// </summary>
public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Source announcement, if this notification was generated from one.</summary>
    public Guid? AnnouncementId { get; set; }
    public Announcement? Announcement { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
    public bool IsRead { get; set; } = false;

    public Priority Priority { get; set; } = Priority.Medium;
    public NotificationDeliveryType DeliveryType { get; set; } = NotificationDeliveryType.InApp;
}
