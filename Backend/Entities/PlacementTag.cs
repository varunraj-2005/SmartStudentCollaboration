namespace VSBians.API.Entities;

/// <summary>
/// Junction: which tags a placement opportunity targets.
/// Composite PK: (PlacementId, TagId).
/// </summary>
public class PlacementTag
{
    public Guid PlacementId { get; set; }
    public PlacementOpportunity Placement { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
