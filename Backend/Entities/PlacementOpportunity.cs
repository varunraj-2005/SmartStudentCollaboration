using VSBians.API.Entities.Base;
using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// A placement or internship opportunity posted by a Teacher or Admin.
/// Targeted to eligible students using tags and/or skill requirements.
/// </summary>
public class PlacementOpportunity : BaseEntity
{
    public string CompanyName { get; set; } = string.Empty;
    public string JobRole { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Text description of eligibility criteria (CGPA, year, etc.).</summary>
    public string? EligibilityCriteria { get; set; }

    public DateTime? ApplicationDeadline { get; set; }
    public DateTime? TestDate { get; set; }
    public DateTime? InterviewDate { get; set; }

    public string? Location { get; set; }

    /// <summary>Offered package/stipend in text form (e.g. "6 LPA", "15,000/month").</summary>
    public string? Package { get; set; }

    public Guid CreatedBy { get; set; }
    public User Creator { get; set; } = null!;

    public MatchingMode MatchingMode { get; set; } = MatchingMode.All;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<PlacementTag> PlacementTags { get; set; } = new List<PlacementTag>();
    public ICollection<PlacementSkill> PlacementSkills { get; set; } = new List<PlacementSkill>();
}
