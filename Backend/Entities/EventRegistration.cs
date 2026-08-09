namespace VSBians.API.Entities;

/// <summary>
/// Records a student's registration for an event.
/// Composite unique constraint: (EventId, StudentId) — prevents duplicate registration.
/// </summary>
public class EventRegistration
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public bool IsCancelled { get; set; } = false;
    public DateTime? CancelledAt { get; set; }
}
