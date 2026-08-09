namespace VSBians.API.Entities;

/// <summary>
/// Junction: which tags an assignment targets.
/// Composite PK: (AssignmentId, TagId).
/// </summary>
public class AssignmentTag
{
    public Guid AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
