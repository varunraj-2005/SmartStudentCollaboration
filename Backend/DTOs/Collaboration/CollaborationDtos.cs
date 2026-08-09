using System.ComponentModel.DataAnnotations;

namespace VSBians.API.DTOs.Collaboration;

public class CreateCollaborationRequest
{
    [Required][MaxLength(200)]
    public string ProjectTitle { get; set; } = string.Empty;

    [Required][MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? RequiredSkills { get; set; }

    [Range(1, 100)]
    public int NumberOfMembers { get; set; } = 2;

    public DateTime? Deadline { get; set; }
}

public class UpdateCollaborationRequest
{
    [MaxLength(200)]
    public string? ProjectTitle { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? RequiredSkills { get; set; }

    [Range(1, 100)]
    public int? NumberOfMembers { get; set; }

    public DateTime? Deadline { get; set; }
}

public class CollaborationRequestDto
{
    public Guid Id { get; set; }
    public string ProjectTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? RequiredSkills { get; set; }
    public int NumberOfMembers { get; set; }
    public int CurrentMembers { get; set; }
    public DateTime? Deadline { get; set; }
    public string CreatorName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsOpen => CurrentMembers < NumberOfMembers;
}

public class StudentMatchDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Skills { get; set; }
    public int MatchingSkillCount { get; set; }
}
