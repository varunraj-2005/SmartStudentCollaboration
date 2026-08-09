using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// System-wide audit trail. Records important actions performed by any user.
/// Used for security review, compliance, and debugging.
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>User who performed the action. Null for unauthenticated actions (e.g. failed login).</summary>
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public AuditAction Action { get; set; }

    /// <summary>Name of the entity affected (e.g. "Announcement", "Tag", "Assignment").</summary>
    public string? EntityType { get; set; }

    /// <summary>ID of the affected entity.</summary>
    public Guid? EntityId { get; set; }

    /// <summary>JSON-serialized details about the action.</summary>
    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
