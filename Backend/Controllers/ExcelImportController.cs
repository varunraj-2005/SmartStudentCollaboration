using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Tag;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Excel bulk tag import endpoint.
/// Accepts .xlsx files with columns: Email | Tag | Action (optional)
/// </summary>
[ApiController]
[Route("api/tags/import")]
[Tags("Tags")]
[Authorize(Policy = "StaffOrAdmin")]
public class ExcelImportController : ControllerBase
{
    private readonly IExcelImportService _importer;
    private readonly ILogger<ExcelImportController> _logger;

    private static readonly string[] AllowedContentTypes =
    {
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.ms-excel",
        "application/octet-stream"
    };

    public ExcelImportController(
        IExcelImportService importer,
        ILogger<ExcelImportController> logger)
    {
        _importer = importer;
        _logger   = logger;
    }

    /// <summary>
    /// Upload an Excel (.xlsx) file to bulk assign or remove tags from students.
    ///
    /// Required columns: Email, Tag
    /// Optional column:  Action (ADD or REMOVE — defaults to ADD if omitted)
    ///
    /// Rules:
    /// - Email is the primary student identifier
    /// - One invalid row never blocks valid rows
    /// - Returns a full per-row report with reasons for any failures
    /// </summary>
    [HttpPost("excel")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB limit
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<ExcelImportResult>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> ImportTags(IFormFile file)
    {
        // ── File validation ────────────────────────────────────────────────
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("No file uploaded."));

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
            return BadRequest(ApiResponse<object>.Fail(
                "Invalid file type. Only .xlsx and .xls files are accepted."));

        // Content-type check (allow octet-stream from some clients)
        if (!AllowedContentTypes.Contains(file.ContentType) && ext != ".xlsx")
            return BadRequest(ApiResponse<object>.Fail(
                "Invalid content type. Upload an Excel file."));

        var userId = GetUserId();

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _importer.ProcessAsync(stream, userId);

            var message = result.SuccessfulAssignments + result.SuccessfulRemovals > 0
                ? $"Import complete: {result.SuccessfulAssignments} assigned, " +
                  $"{result.SuccessfulRemovals} removed, {result.ErrorRows} errors."
                : "Import complete with no successful operations.";

            return Ok(ApiResponse<ExcelImportResult>.Ok(result, message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excel import failed for user {UserId}", userId);
            return StatusCode(500, ApiResponse<object>.ServerError(
                "Excel processing failed. Verify the file format and try again."));
        }
    }

    /// <summary>
    /// Upload an Excel file containing student email IDs to assign a selected tag to all of them.
    /// Reads email column (or 1st column) and ignores all other columns.
    /// </summary>
    [HttpPost("excel-by-tag")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportTagsByEmail([FromQuery] Guid tagId, IFormFile file)
    {
        if (tagId == Guid.Empty)
            return BadRequest(ApiResponse<object>.Fail("Tag ID must be provided."));

        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("No file uploaded."));

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
            return BadRequest(ApiResponse<object>.Fail("Invalid file type. Only .xlsx and .xls files are accepted."));

        var userId = GetUserId();

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _importer.ProcessByTagAsync(stream, tagId, userId);

            var message = result.SuccessfulAssignments > 0
                ? $"Tag import complete: {result.SuccessfulAssignments} assigned, {result.AlreadyAssigned} skipped (already assigned), {result.ErrorRows} errors."
                : "Tag import complete with no new assignments.";

            return Ok(ApiResponse<ExcelImportResult>.Ok(result, message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excel import by tag failed for user {UserId}", userId);
            return StatusCode(500, ApiResponse<object>.ServerError("Excel processing failed. Verify the file format and try again."));
        }
    }


    /// <summary>
    /// Download a sample Excel template with the correct column structure.
    /// </summary>
    [HttpGet("template")]
    public IActionResult DownloadTemplate()
    {
        OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

        using var package = new OfficeOpenXml.ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("TagImport");

        // Headers
        ws.Cells[1, 1].Value = "Email";
        ws.Cells[1, 2].Value = "Tag";
        ws.Cells[1, 3].Value = "Action";

        // Sample rows
        ws.Cells[2, 1].Value = "alice@student.vsbians.edu";
        ws.Cells[2, 2].Value = "PLACEMENT_WILLING";
        ws.Cells[2, 3].Value = "ADD";

        ws.Cells[3, 1].Value = "bob@student.vsbians.edu";
        ws.Cells[3, 2].Value = "FINAL_YEAR";
        ws.Cells[3, 3].Value = "ADD";

        ws.Cells[4, 1].Value = "carol@student.vsbians.edu";
        ws.Cells[4, 2].Value = "PLACEMENT_WILLING";
        ws.Cells[4, 3].Value = "REMOVE";

        // Style header row
        using var headerRange = ws.Cells[1, 1, 1, 3];
        headerRange.Style.Font.Bold = true;
        ws.Column(1).Width = 35;
        ws.Column(2).Width = 25;
        ws.Column(3).Width = 12;

        var bytes = package.GetAsByteArray();
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "vsbians_tag_import_template.xlsx");
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}
