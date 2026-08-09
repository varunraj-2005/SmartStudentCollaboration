namespace VSBians.API.Entities;

/// <summary>
/// Junction: which tags an event targets.
/// Composite PK: (EventId, TagId).
/// </summary>
public class EventTag
{
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
