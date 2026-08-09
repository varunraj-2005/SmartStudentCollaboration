namespace VSBians.API.Entities;

/// <summary>
/// Detailed career interests and preferences for a student.
/// Used by the AI assistant and recommendation engine.
/// </summary>
public class CareerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    /// <summary>Comma-separated or JSON-stored preferred job roles.</summary>
    public string? PreferredJobRoles { get; set; }

    /// <summary>Comma-separated preferred tech stack.</summary>
    public string? PreferredTechnologies { get; set; }

    public bool PlacementInterested { get; set; }
    public bool HigherStudiesInterested { get; set; }
    public bool EntrepreneurshipInterested { get; set; }

    /// <summary>Comma-separated preferred industries.</summary>
    public string? PreferredIndustries { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
