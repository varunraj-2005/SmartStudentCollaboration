namespace VSBians.API.Entities;

/// <summary>
/// A student who has joined a collaboration request/project.
/// </summary>
public class ProjectMember
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RequestId { get; set; }
    public CollaborationRequest Request { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    /// <summary>e.g. "Frontend Developer", "Backend Developer", "ML Engineer"</summary>
    public string? Role { get; set; }
}
