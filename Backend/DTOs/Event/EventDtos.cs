using System.ComponentModel.DataAnnotations;
using VSBians.API.Enums;

namespace VSBians.API.DTOs.Event;

// ─── Requests ─────────────────────────────────────────────────────────────────

public class CreateEventRequest
{
    [Required][MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public EventType EventType { get; set; } = EventType.Other;

    [MaxLength(300)]
    public string? Location { get; set; }

    [Required]
    public DateTime StartDateTime { get; set; }

    [Required]
    public DateTime EndDateTime { get; set; }

    public DateTime? RegistrationDeadline { get; set; }

    public List<Guid> TargetTagIds { get; set; } = new();
    public MatchingMode MatchingMode { get; set; } = MatchingMode.Any;
    public Guid? TargetDepartmentId { get; set; }
    public int? TargetYear { get; set; }

    [MaxLength(10)]
    public string? TargetSection { get; set; }
}

public class UpdateEventRequest
{
    [MaxLength(300)] public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime? StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
    public DateTime? RegistrationDeadline { get; set; }
    public bool? IsActive { get; set; }
}

// ─── Responses ────────────────────────────────────────────────────────────────

public class EventDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public DateTime? RegistrationDeadline { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string MatchingMode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> TargetTagNames { get; set; } = new();
    public int RegistrationCount { get; set; }
    public bool IsRegistered { get; set; }   // populated per-student
    public DateTime CreatedAt { get; set; }
}

public class EventRegistrationDto
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
    public bool IsCancelled { get; set; }
}
