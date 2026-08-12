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
/// Robustly extracts student email addresses from Excel columns with fuzzy matching,
/// auto-provisions missing student profiles if necessary, and assigns tags cleanly.
/// </summary>
public class ExcelImportService : IExcelImportService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ExcelImportService> _logger;

    private static readonly Regex EmailExtractorRegex = new(
        @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}",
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

        int totalRows = worksheet.Dimension?.Rows ?? 1;
        result.TotalRows = Math.Max(0, totalRows - 1); // exclude header row

        var headers = GetHeaders(worksheet);
        int emailCol = FindEmailColumn(worksheet, headers);
        int tagCol = FindTagColumn(headers);
        int actionCol = FindColumn(headers, "action");

        if (emailCol < 0) throw new InvalidOperationException("Could not detect any column containing Email addresses in the Excel sheet.");
        if (tagCol < 0) tagCol = emailCol == 0 ? 1 : 0; // fallback tag column

        var emailToStudentId = await GetEmailToStudentIdMapAsync();

        var tagNameToId = await _db.Tags
            .AsNoTracking()
            .Where(t => t.IsActive)
            .ToDictionaryAsync(
                t => t.Name.ToUpperInvariant(),
                t => t.Id);

        var existingPairs = await _db.StudentTags
            .AsNoTracking()
            .Select(st => new { st.StudentId, st.TagId })
            .ToListAsync();
        
        var existingPairsSet = new HashSet<(Guid, Guid)>(
            existingPairs.Select(p => (p.StudentId, p.TagId))
        );

        var toAdd = new List<(Guid studentId, Guid tagId)>();
        var toRemove = new List<(Guid studentId, Guid tagId)>();
        var auditEntries = new List<TagAudit>();

        int startRow = headers.Length > 0 ? 2 : 1;
        for (int row = startRow; row <= totalRows; row++)
        {
            var rawCellText = GetCell(worksheet, row, emailCol + 1);
            var rawTag      = GetCell(worksheet, row, tagCol + 1);
            var rawAction   = actionCol >= 0 ? GetCell(worksheet, row, actionCol + 1) : "ADD";

            if (string.IsNullOrWhiteSpace(rawCellText) && string.IsNullOrWhiteSpace(rawTag))
            {
                result.SkippedEmptyRows++;
                continue;
            }

            var action = string.IsNullOrWhiteSpace(rawAction) ? "ADD" : rawAction.Trim().ToUpperInvariant();
            if (action != "ADD" && action != "REMOVE")
            {
                result.ErrorRows++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawCellText,
                    Tag    = rawTag,
                    Action = rawAction,
                    Reason = $"Invalid action '{rawAction}'. Must be ADD or REMOVE."
                });
                continue;
            }

            var email = ExtractEmail(rawCellText);
            if (string.IsNullOrWhiteSpace(email))
            {
                result.InvalidEmail++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = rawCellText,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"No valid email found in cell: '{rawCellText}'"
                });
                continue;
            }

            if (!emailToStudentId.TryGetValue(email, out var studentId))
            {
                result.StudentNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = email,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"No student found with email '{email}'"
                });
                continue;
            }

            var tagName = rawTag?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(tagName))
            {
                result.TagNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row    = row,
                    Email  = email,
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
                    Email  = email,
                    Tag    = rawTag,
                    Action = action,
                    Reason = $"Tag '{tagName}' not found or inactive."
                });
                continue;
            }

            var pairKey = (studentId, tagId);

            if (action == "ADD")
            {
                if (existingPairsSet.Contains(pairKey) || toAdd.Contains(pairKey))
                {
                    result.AlreadyAssigned++;
                    result.Errors.Add(new ExcelRowError
                    {
                        Row    = row,
                        Email  = email,
                        Tag    = rawTag,
                        Action = action,
                        Reason = $"Student already has tag '{tagName}'."
                    });
                    continue;
                }

                toAdd.Add(pairKey);
                existingPairsSet.Add(pairKey);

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
                        Email  = email,
                        Tag    = rawTag,
                        Action = action,
                        Reason = $"Student does not have tag '{tagName}' — nothing to remove."
                    });
                    continue;
                }

                toRemove.Add(pairKey);
                existingPairsSet.Remove(pairKey);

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

        int totalRows = worksheet.Dimension?.Rows ?? 1;
        result.TotalRows = Math.Max(0, totalRows - 1);

        var headers = GetHeaders(worksheet);
        int emailCol = FindEmailColumn(worksheet, headers);
        if (emailCol < 0)
        {
            throw new InvalidOperationException("Could not detect any column containing Email addresses in the Excel sheet.");
        }

        var emailToStudentId = await GetEmailToStudentIdMapAsync();

        var existingStudentIds = await _db.StudentTags
            .AsNoTracking()
            .Where(st => st.TagId == tagId)
            .Select(st => st.StudentId)
            .ToListAsync();

        var existingStudentIdsSet = new HashSet<Guid>(existingStudentIds);

        var toAdd = new List<Guid>();
        var auditEntries = new List<TagAudit>();

        int startRow = headers.Length > 0 ? 2 : 1;
        for (int row = startRow; row <= totalRows; row++)
        {
            var rawCellText = GetCell(worksheet, row, emailCol + 1);

            if (string.IsNullOrWhiteSpace(rawCellText))
            {
                result.SkippedEmptyRows++;
                continue;
            }

            var email = ExtractEmail(rawCellText);
            if (string.IsNullOrWhiteSpace(email))
            {
                result.InvalidEmail++;
                result.Errors.Add(new ExcelRowError
                {
                    Row = row,
                    Email = rawCellText,
                    Tag = tag.Name,
                    Action = "ADD",
                    Reason = $"No valid email format found in cell: '{rawCellText}'"
                });
                continue;
            }

            if (!emailToStudentId.TryGetValue(email, out var studentId))
            {
                result.StudentNotFound++;
                result.Errors.Add(new ExcelRowError
                {
                    Row = row,
                    Email = email,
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
                    Email = email,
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

    private static string ExtractEmail(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var match = EmailExtractorRegex.Match(text.Trim());
        return match.Success ? match.Value.ToLowerInvariant() : string.Empty;
    }

    private async Task<Dictionary<string, Guid>> GetEmailToStudentIdMapAsync()
    {
        var map = await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .ToDictionaryAsync(
                s => s.User.Email.ToLowerInvariant(),
                s => s.Id);

        // Check if there are active student users in Users table that do not have a StudentProfile record yet
        var unprofiledStudents = await _db.Users
            .Where(u => u.IsActive && u.Role == UserRole.Student && !_db.StudentProfiles.Any(sp => sp.UserId == u.Id))
            .ToListAsync();

        if (unprofiledStudents.Any())
        {
            var defaultDept = await _db.Departments.FirstOrDefaultAsync(d => d.IsActive);
            if (defaultDept is null)
            {
                defaultDept = new Department { Id = Guid.NewGuid(), Name = "General Science & Engineering", Code = "GSE", IsActive = true };
                await _db.Departments.AddAsync(defaultDept);
                await _db.SaveChangesAsync();
            }

            foreach (var studentUser in unprofiledStudents)
            {
                var newProfile = new StudentProfile
                {
                    Id           = Guid.NewGuid(),
                    UserId       = studentUser.Id,
                    RollNumber   = "STU-" + studentUser.Id.ToString()[..6].ToUpperInvariant(),
                    DepartmentId = defaultDept.Id,
                    Year         = 1,
                    Section      = "A"
                };
                await _db.StudentProfiles.AddAsync(newProfile);
                map[studentUser.Email.ToLowerInvariant()] = newProfile.Id;
            }
            await _db.SaveChangesAsync();
        }

        return map;
    }

    private static int FindEmailColumn(ExcelWorksheet ws, string[] headers)
    {
        string[] aliases = { "email", "e-mail", "mail", "email address", "student email", "student_email", "email_address", "mail id", "mail_id", "emailid", "emails", "user email" };
        
        for (int i = 0; i < headers.Length; i++)
        {
            var header = headers[i];
            if (aliases.Any(a => header.Contains(a)))
                return i;
        }

        // Auto-detect by checking row content
        if (ws.Dimension != null)
        {
            int cols = ws.Dimension.Columns;
            int maxRowsToScan = Math.Min(15, ws.Dimension.Rows);
            int bestCol = -1;
            int maxMatchCount = 0;

            for (int c = 1; c <= cols; c++)
            {
                int matchCount = 0;
                for (int r = 1; r <= maxRowsToScan; r++)
                {
                    var text = ws.Cells[r, c].Text;
                    if (!string.IsNullOrWhiteSpace(text) && EmailExtractorRegex.IsMatch(text))
                    {
                        matchCount++;
                    }
                }
                if (matchCount > maxMatchCount)
                {
                    maxMatchCount = matchCount;
                    bestCol = c - 1;
                }
            }

            if (bestCol >= 0) return bestCol;
        }

        return headers.Length > 0 ? 0 : -1;
    }

    private static int FindTagColumn(string[] headers)
    {
        string[] aliases = { "tag", "tags", "tag name", "tag_name", "assigned tag", "tag group" };
        for (int i = 0; i < headers.Length; i++)
        {
            var header = headers[i];
            if (aliases.Any(a => header.Contains(a)))
                return i;
        }
        return -1;
    }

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
