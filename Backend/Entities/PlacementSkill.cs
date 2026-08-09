namespace VSBians.API.Entities;

/// <summary>
/// Junction: which skills a placement opportunity requires.
/// Composite PK: (PlacementId, SkillId).
/// </summary>
public class PlacementSkill
{
    public Guid PlacementId { get; set; }
    public PlacementOpportunity Placement { get; set; } = null!;

    public Guid SkillId { get; set; }
    public Skill Skill { get; set; } = null!;
}
