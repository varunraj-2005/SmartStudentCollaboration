using VSBians.API.Entities.Base;
using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// Central user account shared across all roles (Student, Teacher, Admin).
/// </summary>
public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Must be unique. Used as primary identifier for Excel imports.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>BCrypt hash. Never store plain text.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public StudentProfile? StudentProfile { get; set; }
    public TeacherProfile? TeacherProfile { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
