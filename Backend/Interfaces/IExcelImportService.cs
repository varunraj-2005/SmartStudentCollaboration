using VSBians.API.DTOs.Tag;

namespace VSBians.API.Interfaces;

public interface IExcelImportService
{
    /// <summary>
    /// Processes an uploaded Excel file and bulk-assigns or removes tags from students.
    ///
    /// Expected columns: Email | Tag | Action (optional — defaults to ADD)
    /// Action values: ADD | REMOVE
    ///
    /// Rules:
    /// - Email is the primary student identifier (case-insensitive, trimmed)
    /// - One invalid row never blocks valid rows from processing
    /// - Returns a full report including row-level errors
    /// </summary>
    Task<ExcelImportResult> ProcessAsync(Stream fileStream, Guid performedByUserId);

    /// <summary>
    /// Bulk assigns a specific tag to students identified by their email in an uploaded Excel file.
    /// Uses only the Email column; ignores all other columns.
    /// Skips students who already have the tag assigned.
    /// </summary>
    Task<ExcelImportResult> ProcessByTagAsync(Stream fileStream, Guid tagId, Guid performedByUserId);
}
