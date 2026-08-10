using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.Text.RegularExpressions;
using VSBians.API.Data;
using VSBians.API.DTOs.Tag;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

/// <summary>
/// Processes Excel files for bulk tag assignment/removal.
/// Each row is processed independently — one failure never blocks other rows.
/// All successful operations are committed in a single SaveChangesAsync call at the end.
/// </summary>
public class ExcelImportService : IExcelImportService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ExcelImportService> _logger;

    // Pre-compiled email regex for performance
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public ExcelImportService(ApplicationDbContext db, ILogger<ExcelImportService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<ExcelImportResult> ProcessAsync(Stream fileStream, Guid performedByUserId)
    {
        var result = new ExcelImportResult();

        using var package = new ExcelPackage(fileStream);
        var worksheet = package.Workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("The Excel file contains no worksheets.");

        // ── Validate headers ─────────────────────────────────────────────────
        var headers = GetHeaders(worksheet);
        int emailCol  = FindColumn(headers, "email");
        int tagCol    = FindColumn(headers, "tag");
        int actionCol = FindColumn(headers, "action"); // optional

        if (emailCol < 0) throw new InvalidOperationException("Required column 'Email' not found.");
        if (tagCol   < 0) throw new InvalidOperationException("Required column 'Tag' not found.");

        int totalRows = worksheet.Dimension?.Rows ?? 1;
        result.TotalRows = Math.Max(0, totalRows - 1); // exclude header row

        // ── Pre-load all users and tags into memory for fast lookups ──────────
        // This avoids N+1 queries — one query per table, not per row
        var emailToStudentId = await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .ToDictionaryAsync(
                s => s.User.Email.ToLowerInvariant(),
                s => s.Id);

        var tagNameToId = await _db.Tags
            .AsNoTracking()
            .Where(t => t.IsActive)
            .ToDictionaryAsync(
                t => t.Name.ToUpperInvariant(),
                t => t.Id);

        // Load existing student-tag pairs to detect duplicates without extra queries
        var existingPairs = await _db.StudentTags
            .AsNoTracking()
            .Select(st => new { st.StudentId, st.TagId })
            .ToListAsync()
            .ConfigureAwait(false);
        
        var existingPairsSet = new HashSet<(Guid, Guid)>(
            existingPairs.Select(p => (p.StudentId, p.TagId))
        );

        // ── Process rows ──────────────────────────────────────────────────────
        var toAdd    = new List<(Guid studentId, Guid tagId)>();
        var toRemove = new List<(Guid studentId, Guid tagId)>();
        var auditEntries = new List<TagAudit>();

        for (int row = 2; row <= totalRows; row++)
        {
            var rawEmail  = GetCell(worksheet, row, emailCol + 1);
            var rawTag    = GetCell(worksheet, row, tagCol + 1);
            var rawAction = actionCol >= 0 ? GetCell(worksheet, row, actionCol + 1) : "ADD";

            // Skip fully empty rows
            if (string.IsNullOrWhiteSpace(rawEmail) && string.IsNullOrWhiteSpace(rawTag))
            {
                result.SkippedEmptyRows++;
                continue;
            }

            var action = string.IsNullOrWhiteSpace(rawAction) ? "ADD"
                       : rawAction.Trim().ToUpperInvariant();

            // Validate action
            if (action != "ADD" && action != "REMOVE")
            {
                result.ErrorRows++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawEmail,
                    Tag    = rawTag,
                    Action = rawAction,
                    Reason = $"Invalid action '{rawAction}'. Must be ADD or REMOVE."
                });
                continue;
            }

            // Validate email
            var email = rawEmail?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!EmailRegex.IsMatch(email))
            {
                result.InvalidEmail++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawEmail,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"Invalid email format: '{rawEmail}'"
                });
                continue;
            }

            // Look up student
            if (!emailToStudentId.TryGetValue(email, out var studentId))
            {
                result.StudentNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawEmail,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"No student found with email '{email}'"
                });
                continue;
            }

            // Validate and look up tag
            var tagName = rawTag?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(tagName))
            {
                result.TagNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawEmail,
                    Tag    = rawTag,
                    Action = action,
                    Reason = "Tag name is empty."
                });
                continue;
            }

            if (!tagNameToId.TryGetValue(tagName, out var tagId))
            {
                result.TagNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawEmail,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"Tag '{tagName}' not found or inactive."
                });
                continue;
            }

            var pair = new { studentId, tagId };
            var pairKey = (studentId, tagId);

            if (action == "ADD")
            {
                if (existingPairsSet.Contains(pairKey) || toAdd.Contains(pairKey))
                {
                    result.AlreadyAssigned++;
                    result.Errors.Add(new ExcelRowError
                    {
                        Row    = row,
                        Email  = rawEmail,
                        Tag    = rawTag,
                        Action = action,
                        Reason = $"Student already has tag '{tagName}'."
                    });
                    continue;
                }

                toAdd.Add(pairKey);
                existingPairsSet.Add(pairKey); // prevent duplicate within same file

                auditEntries.Add(new TagAudit
                {
                    Id          = Guid.NewGuid(),
                    StudentId   = studentId,
                    TagId       = tagId,
                    Action      = TagAuditAction.Assigned,
                    PerformedBy = performedByUserId,
                    Source      = TagSource.ExcelImport
                });
                result.SuccessfulAssignments++;
            }
            else // REMOVE
            {
                if (!existingPairsSet.Contains(pairKey))
                {
                    result.NotAssigned++;
                    result.Errors.Add(new ExcelRowError
                    {
                        Row    = row,
                        Email  = rawEmail,
                        Tag    = rawTag,
                        Action = action,
                        Reason = $"Student does not have tag '{tagName}' — nothing to remove."
                    });
                    continue;
                }

                toRemove.Add(pairKey);
                existingPairsSet.Remove(pairKey); // track removal within same file

                auditEntries.Add(new TagAudit
                {
                    Id          = Guid.NewGuid(),
                    StudentId   = studentId,
                    TagId       = tagId,
                    Action      = TagAuditAction.Removed,
                    PerformedBy = performedByUserId,
                    Source      = TagSource.ExcelImport
                });
                result.SuccessfulRemovals++;
            }
        }

        // ── Persist all changes in one batch ──────────────────────────────────
        if (toAdd.Any())
        {
            var newTags = toAdd.Select(p => new StudentTag
            {
                Id         = Guid.NewGuid(),
                StudentId  = p.studentId,
                TagId      = p.tagId,
                AssignedBy = performedByUserId,
                Source     = TagSource.ExcelImport
            });
            await _db.StudentTags.AddRangeAsync(newTags);
        }

        if (toRemove.Any())
        {
            var removeKeys = toRemove.ToHashSet();
            var existing = await _db.StudentTags
                .Where(st => toRemove.Select(r => r.studentId).Contains(st.StudentId))
                .ToListAsync();

            var toDelete = existing.Where(st => removeKeys.Contains((st.StudentId, st.TagId)));
            _db.StudentTags.RemoveRange(toDelete);
        }

        if (auditEntries.Any())
            await _db.TagAudits.AddRangeAsync(auditEntries);

        if (toAdd.Any() || toRemove.Any())
            await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Excel import by {UserId}: {Add} added, {Remove} removed, {Errors} errors from {Total} rows",
            performedByUserId, result.SuccessfulAssignments, result.SuccessfulRemovals,
            result.ErrorRows, result.TotalRows);

        return result;
    }

    public async Task<ExcelImportResult> ProcessByTagAsync(Stream fileStream, Guid tagId, Guid performedByUserId)
    {
        var result = new ExcelImportResult();

        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == tagId && t.IsActive);
        if (tag == null)
        {
            throw new InvalidOperationException("Specified tag was not found or is inactive.");
        }

        using var package = new ExcelPackage(fileStream);
        var worksheet = package.Workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("The Excel file contains no worksheets.");

        var headers = GetHeaders(worksheet);
        int emailCol = FindColumn(headers, "email");
        if (emailCol < 0 && headers.Length > 0)
        {
            // Fallback to first column if header 'email' isn't explicitly named 'email'
            emailCol = 0;
        }
        else if (emailCol < 0)
        {
            throw new InvalidOperationException("No columns found in Excel worksheet.");
        }

        int totalRows = worksheet.Dimension?.Rows ?? 1;
        result.TotalRows = Math.Max(0, totalRows - 1);

        var emailToStudentId = await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .ToDictionaryAsync(
                s => s.User.Email.ToLowerInvariant(),
                s => s.Id);

        var existingStudentIds = await _db.StudentTags
            .AsNoTracking()
            .Where(st => st.TagId == tagId)
            .Select(st => st.StudentId)
            .ToListAsync();

        var existingStudentIdsSet = new HashSet<Guid>(existingStudentIds);

        var toAdd = new List<Guid>();
        var auditEntries = new List<TagAudit>();

        for (int row = 2; row <= totalRows; row++)
        {
            var rawEmail = GetCell(worksheet, row, emailCol + 1);

            if (string.IsNullOrWhiteSpace(rawEmail))
            {
                result.SkippedEmptyRows++;
                continue;
            }

            var email = rawEmail.Trim().ToLowerInvariant();
            if (!EmailRegex.IsMatch(email))
            {
                result.InvalidEmail++;
                result.Errors.Add(new ExcelRowError
                {
                    Row = row,
                    Email = rawEmail,
                    Tag = tag.Name,
                    Action = "ADD",
                    Reason = $"Invalid email format: '{rawEmail}'"
                });
                continue;
            }

            if (!emailToStudentId.TryGetValue(email, out var studentId))
            {
                result.StudentNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row = row,
                    Email = rawEmail,
                    Tag = tag.Name,
                    Action = "ADD",
                    Reason = $"No student found with email '{email}'"
                });
                continue;
            }

            if (existingStudentIdsSet.Contains(studentId) || toAdd.Contains(studentId))
            {
                result.AlreadyAssigned++;
                result.Errors.Add(new ExcelRowError
                {
                    Row = row,
                    Email = rawEmail,
                    Tag = tag.Name,
                    Action = "ADD",
                    Reason = $"Student already has tag '{tag.Name}'."
                });
                continue;
            }

            toAdd.Add(studentId);
            existingStudentIdsSet.Add(studentId);

            auditEntries.Add(new TagAudit
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                TagId = tagId,
                Action = TagAuditAction.Assigned,
                PerformedBy = performedByUserId,
                Source = TagSource.ExcelImport
            });
            result.SuccessfulAssignments++;
        }

        if (toAdd.Any())
        {
            var newTags = toAdd.Select(sid => new StudentTag
            {
                Id = Guid.NewGuid(),
                StudentId = sid,
                TagId = tagId,
                AssignedBy = performedByUserId,
                Source = TagSource.ExcelImport
            });
            await _db.StudentTags.AddRangeAsync(newTags);
        }

        if (auditEntries.Any())
        {
            await _db.TagAudits.AddRangeAsync(auditEntries);
        }

        if (toAdd.Any())
        {
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation(
            "Excel tag-by-email import by {UserId}: {Add} added, {Errors} errors from {Total} rows",
            performedByUserId, result.SuccessfulAssignments, result.ErrorRows, result.TotalRows);

        return result;
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static string[] GetHeaders(ExcelWorksheet ws)
    {
        if (ws.Dimension == null) return Array.Empty<string>();
        int cols = ws.Dimension.Columns;
        var headers = new string[cols];
        for (int c = 1; c <= cols; c++)
            headers[c - 1] = ws.Cells[1, c].Text?.Trim().ToLowerInvariant() ?? string.Empty;
        return headers;
    }

    private static int FindColumn(string[] headers, string name)
        => Array.IndexOf(headers, name.ToLowerInvariant());

    private static string GetCell(ExcelWorksheet ws, int row, int col)
        => ws.Cells[row, col].Text?.Trim() ?? string.Empty;
}
