using System.ComponentModel.DataAnnotations;
using VSBians.API.Enums;

namespace VSBians.API.DTOs.Announcement;

// ─── Requests ─────────────────────────────────────────────────────────────────

public class CreateAnnouncementRequest
{
    [Required][MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;

    public AnnouncementCategory Category { get; set; } = AnnouncementCategory.General;
    public Priority Priority { get; set; } = Priority.Medium;

    /// <summary>Tag IDs to target. Empty = broadcast to all students.</summary>
    public List<Guid> TargetTagIds { get; set; } = new();

    public MatchingMode MatchingMode { get; set; } = MatchingMode.All;

    public bool ActionRequired { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

public class UpdateAnnouncementRequest
{
    [MaxLength(300)] public string? Title { get; set; }
    public string? Message { get; set; }
    public AnnouncementCategory? Category { get; set; }
    public Priority? Priority { get; set; }
    public bool? ActionRequired { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool? IsActive { get; set; }
}

// ─── Responses ────────────────────────────────────────────────────────────────

public class AnnouncementDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime? Deadline { get; set; }
    public bool ActionRequired { get; set; }
    public string MatchingMode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> TargetTagNames { get; set; } = new();
    public int StudentsReached { get; set; }
}

public class AnnouncementStatsDto
{
    public Guid AnnouncementId { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<string> TargetTagNames { get; set; } = new();
    public string MatchingMode { get; set; } = string.Empty;
    public int StudentsReached { get; set; }
    public int ReadCount { get; set; }
    public int UnreadCount { get; set; }
}

public class CreateAnnouncementResponse
{
    public AnnouncementDto Announcement { get; set; } = null!;
    public int StudentsReached { get; set; }
    public int NotificationsCreated { get; set; }
}
