namespace VSBians.API.DTOs.Tag;

// ─── Response ─────────────────────────────────────────────────────────────────

public class ExcelImportResult
{
    public int TotalRows { get; set; }
    public int SuccessfulAssignments { get; set; }
    public int SuccessfulRemovals { get; set; }
    public int AlreadyAssigned { get; set; }
    public int NotAssigned { get; set; }        // tried REMOVE but tag wasn't on student
    public int StudentNotFound { get; set; }
    public int TagNotFound { get; set; }
    public int InvalidEmail { get; set; }
    public int SkippedEmptyRows { get; set; }
    public int ErrorRows { get; set; }
    public List<ExcelRowError> Errors { get; set; } = new();
}

public class ExcelRowError
{
    public int Row { get; set; }
    public string? Email { get; set; }
    public string? Tag { get; set; }
    public string? Action { get; set; }
    public string Reason { get; set; } = string.Empty;
}
