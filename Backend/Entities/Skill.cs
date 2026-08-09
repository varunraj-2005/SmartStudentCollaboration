using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// A technology or domain skill. e.g. Java, Python, C#, React.
/// </summary>
public class Skill : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Navigation properties
    public ICollection<StudentSkill> StudentSkills { get; set; } = new List<StudentSkill>();
    public ICollection<PlacementSkill> PlacementSkills { get; set; } = new List<PlacementSkill>();
}
