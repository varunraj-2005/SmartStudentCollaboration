using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Tag;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class TagService : ITagService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<TagService> _logger;

    public TagService(ApplicationDbContext db, ILogger<TagService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    // ─── Tag CRUD ─────────────────────────────────────────────────────────────

    public async Task<List<TagDto>> GetAllTagsAsync()
    {
        return await _db.Tags
            .AsNoTracking()
            .Include(t => t.Creator)
            .Include(t => t.StudentTags)
            .OrderBy(t => t.Name)
            .Select(t => new TagDto
            {
                Id            = t.Id,
                Name          = t.Name,
                Description   = t.Description,
                IsActive      = t.IsActive,
                CreatedBy     = t.CreatedBy,
                CreatedByName = t.Creator.Name,
                CreatedAt     = t.CreatedAt,
                StudentCount  = t.StudentTags.Count
            }).ToListAsync();
    }

    public async Task<TagDto> GetTagByIdAsync(Guid id)
    {
        var tag = await _db.Tags
            .AsNoTracking()
            .Include(t => t.Creator)
            .Include(t => t.StudentTags)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Tag '{id}' not found.");

        return MapTag(tag);
    }

    public async Task<TagDto> CreateTagAsync(CreateTagRequest request, Guid createdByUserId)
    {
        // Tag names must be unique (case-insensitive)
        var name = request.Name.Trim();
        var lowerName = name.ToLower();
        if (await _db.Tags.AnyAsync(t => t.Name.ToLower() == lowerName))
            throw new ArgumentException($"Tag '{name}' already exists.");

        var tag = new Tag
        {
            Id          = Guid.NewGuid(),
            Name        = name,
            Description = request.Description?.Trim(),
            CreatedBy   = createdByUserId,
            IsActive    = true
        };
        await _db.Tags.AddAsync(tag);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Tag '{Name}' created by user {UserId}", name, createdByUserId);
        return await GetTagByIdAsync(tag.Id);
    }

    public async Task<TagDto> UpdateTagAsync(Guid id, UpdateTagRequest request)
    {
        var tag = await _db.Tags.FindAsync(id)
            ?? throw new KeyNotFoundException($"Tag '{id}' not found.");

        if (request.Description is not null) tag.Description = request.Description.Trim();
        if (request.IsActive    is not null) tag.IsActive    = request.IsActive.Value;

        await _db.SaveChangesAsync();
        return await GetTagByIdAsync(id);
    }

    public async Task DeleteTagAsync(Guid id)
    {
        var tag = await _db.Tags.FindAsync(id)
            ?? throw new KeyNotFoundException($"Tag '{id}' not found.");

        // Soft-delete: deactivate instead of hard delete to preserve audit trail
        tag.IsActive = false;
        await _db.SaveChangesAsync();
    }

    // ─── Student-Tag assignment ───────────────────────────────────────────────

    public async Task<TagStudentsResponse> GetStudentsByTagAsync(Guid tagId)
    {
        var tag = await _db.Tags.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tagId)
            ?? throw new KeyNotFoundException("Tag not found.");

        var students = await _db.StudentTags
            .AsNoTracking()
            .Include(st => st.Student).ThenInclude(s => s.User)
            .Include(st => st.Student).ThenInclude(s => s.Department)
            .Where(st => st.TagId == tagId)
            .OrderBy(st => st.Student.User.Name)
            .Select(st => new TaggedStudentDto
            {
                StudentId      = st.StudentId,
                Name           = st.Student.User.Name,
                Email          = st.Student.User.Email,
                RollNumber     = st.Student.RollNumber,
                DepartmentName = st.Student.Department.Name,
                Year           = st.Student.Year,
                AssignedSource = st.Source.ToString(),
                AssignedAt     = st.AssignedAt
            }).ToListAsync();

        return new TagStudentsResponse
        {
            TagId         = tagId,
            TagName       = tag.Name,
            TotalStudents = students.Count,
            Students      = students
        };
    }

    public async Task AssignTagToStudentAsync(
        Guid studentId, Guid tagId, Guid assignedByUserId, string? notes = null)
    {
        // Validate both exist
        if (!await _db.StudentProfiles.AnyAsync(s => s.Id == studentId))
            throw new KeyNotFoundException("Student not found.");

        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == tagId && t.IsActive)
            ?? throw new KeyNotFoundException("Tag not found or inactive.");

        // Prevent duplicate
        if (await _db.StudentTags.AnyAsync(st => st.StudentId == studentId && st.TagId == tagId))
            throw new ArgumentException($"Student already has tag '{tag.Name}'.");

        // Assign
        var studentTag = new StudentTag
        {
            Id         = Guid.NewGuid(),
            StudentId  = studentId,
            TagId      = tagId,
            AssignedBy = assignedByUserId,
            Source     = TagSource.Manual
        };
        await _db.StudentTags.AddAsync(studentTag);

        // Audit
        await WriteAuditAsync(studentId, tagId, TagAuditAction.Assigned,
            assignedByUserId, TagSource.Manual, notes);

        await _db.SaveChangesAsync();
        _logger.LogInformation("Tag '{Tag}' assigned to student {StudentId} by {UserId}",
            tag.Name, studentId, assignedByUserId);
    }

    public async Task RemoveTagFromStudentAsync(
        Guid studentId, Guid tagId, Guid removedByUserId, string? notes = null)
    {
        var studentTag = await _db.StudentTags
            .FirstOrDefaultAsync(st => st.StudentId == studentId && st.TagId == tagId)
            ?? throw new KeyNotFoundException("Student does not have this tag.");

        _db.StudentTags.Remove(studentTag);

        // Audit the removal
        await WriteAuditAsync(studentId, tagId, TagAuditAction.Removed,
            removedByUserId, TagSource.Manual, notes);

        await _db.SaveChangesAsync();
        _logger.LogInformation("Tag {TagId} removed from student {StudentId} by {UserId}",
            tagId, studentId, removedByUserId);
    }

    // ─── Audit ────────────────────────────────────────────────────────────────

    public async Task<List<TagAuditDto>> GetTagAuditAsync(
        Guid? studentId, Guid? tagId, int limit = 100)
    {
        var query = _db.TagAudits
            .AsNoTracking()
            .Include(ta => ta.Tag)
            .Include(ta => ta.Student).ThenInclude(s => s.User)
            .Include(ta => ta.PerformedByUser)
            .AsQueryable();

        if (studentId.HasValue) query = query.Where(ta => ta.StudentId == studentId.Value);
        if (tagId.HasValue)     query = query.Where(ta => ta.TagId     == tagId.Value);

        return await query
            .OrderByDescending(ta => ta.PerformedAt)
            .Take(limit)
            .Select(ta => new TagAuditDto
            {
                Id              = ta.Id,
                TagId           = ta.TagId,
                TagName         = ta.Tag.Name,
                StudentId       = ta.StudentId,
                StudentName     = ta.Student.User.Name,
                Action          = ta.Action.ToString(),
                Source          = ta.Source.ToString(),
                PerformedByName = ta.PerformedByUser.Name,
                PerformedAt     = ta.PerformedAt,
                Notes           = ta.Notes
            }).ToListAsync();
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    private async Task WriteAuditAsync(
        Guid studentId, Guid tagId, TagAuditAction action,
        Guid performedBy, TagSource source, string? notes)
    {
        await _db.TagAudits.AddAsync(new TagAudit
        {
            Id          = Guid.NewGuid(),
            StudentId   = studentId,
            TagId       = tagId,
            Action      = action,
            PerformedBy = performedBy,
            Source      = source,
            Notes       = notes
        });
    }

    private static TagDto MapTag(Tag t) => new()
    {
        Id            = t.Id,
        Name          = t.Name,
        Description   = t.Description,
        IsActive      = t.IsActive,
        CreatedBy     = t.CreatedBy,
        CreatedByName = t.Creator?.Name ?? string.Empty,
        CreatedAt     = t.CreatedAt,
        StudentCount  = t.StudentTags?.Count ?? 0
    };
}
