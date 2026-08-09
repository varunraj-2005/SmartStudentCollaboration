using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// A student's request to find collaborators for a project.
/// The backend recommends matches based on skill matching.
/// </summary>
public class CollaborationRequest : BaseEntity
{
    public string ProjectTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Comma-separated or JSON list of required skill names.</summary>
    public string? RequiredSkills { get; set; }

    public int NumberOfMembers { get; set; } = 2;
    public DateTime? Deadline { get; set; }

    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
}
