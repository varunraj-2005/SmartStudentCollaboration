using System.ComponentModel.DataAnnotations;

namespace VSBians.API.DTOs.Placement;

public class CreatePlacementRequest
{
    [Required][MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required][MaxLength(150)]
    public string JobRole { get; set; } = string.Empty;

    [Required][MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? RequiredSkills { get; set; }

    [MaxLength(500)]
    public string? EligibilityCriteria { get; set; }

    [Required]
    public DateTime ApplicationDeadline { get; set; }

    public DateTime? TestDate { get; set; }
    public DateTime? InterviewDate { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    [Range(0, 10000000)]
    public decimal? Package { get; set; }

    public List<Guid> TargetTagIds { get; set; } = new();
}

public class UpdatePlacementRequest
{
    [MaxLength(200)]
    public string? CompanyName { get; set; }

    [MaxLength(150)]
    public string? JobRole { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? RequiredSkills { get; set; }

    [MaxLength(500)]
    public string? EligibilityCriteria { get; set; }

    public DateTime? ApplicationDeadline { get; set; }
    public DateTime? TestDate { get; set; }
    public DateTime? InterviewDate { get; set; }

    [MaxLength(200)]
    public string? Location { get; set; }

    [Range(0, 10000000)]
    public decimal? Package { get; set; }

    public List<Guid>? TargetTagIds { get; set; }
}

public class PlacementOpportunityDto
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string JobRole { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? RequiredSkills { get; set; }
    public string? EligibilityCriteria { get; set; }
    public DateTime ApplicationDeadline { get; set; }
    public DateTime? TestDate { get; set; }
    public DateTime? InterviewDate { get; set; }
    public string? Location { get; set; }
    public string? Package { get; set; }
    public List<string> TargetTags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}
