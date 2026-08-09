using VSBians.API.Entities.Base;
using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A college event (workshop, seminar, placement drive, hackathon, etc.).
/// Can be targeted to specific students using tags or dept/year/section filters.
/// </summary>
public class Event : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public EventType EventType { get; set; }
    public string? Location { get; set; }

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public DateTime? RegistrationDeadline { get; set; }

    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    // Optional demographic filters (supplemental to tags)
    public Guid? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }
    public int? TargetYear { get; set; }
    public string? TargetSection { get; set; }

    public MatchingMode MatchingMode { get; set; } = MatchingMode.Any;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<EventTag> EventTags { get; set; } = new List<EventTag>();
    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
