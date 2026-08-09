using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Assignment;
using VSBians.API.DTOs.Common;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class AssignmentService : IAssignmentService
{
    private readonly ApplicationDbContext _db;
    private readonly ITargetingService _targeting;
    private readonly IGoogleDriveService _drive;
    private readonly ILogger<AssignmentService> _logger;

    public AssignmentService(
        ApplicationDbContext db,
        ITargetingService targeting,
        IGoogleDriveService drive,
        ILogger<AssignmentService> logger)
    {
        _db        = db;
        _targeting = targeting;
        _drive     = drive;
        _logger    = logger;
    }

    // ─── Assignment CRUD ──────────────────────────────────────────────────────

    public async Task<AssignmentDto> CreateAsync(
        CreateAssignmentRequest request, Guid createdByUserId)
    {
        if (request.DueDate <= DateTime.UtcNow)
            throw new ArgumentException("Due date must be in the future.");

        var assignment = new Assignment
        {
            Id                 = Guid.NewGuid(),
            Title              = request.Title.Trim(),
            Description        = request.Description.Trim(),
            Subject            = request.Subject.Trim(),
            CreatedBy          = createdByUserId,
            DueDate            = request.DueDate,
            MaximumMarks       = request.MaximumMarks,
            MatchingMode       = request.MatchingMode,
            TargetDepartmentId = request.TargetDepartmentId,
            TargetYear         = request.TargetYear,
            TargetSection      = request.TargetSection,
            AllowResubmission  = request.AllowResubmission,
            Status             = AssignmentStatus.Published,
            IsActive           = true
        };
        await _db.Assignments.AddAsync(assignment);

        foreach (var tagId in request.TargetTagIds.Distinct())
            await _db.AssignmentTags.AddAsync(new AssignmentTag
            {
                AssignmentId = assignment.Id, TagId = tagId
            });

        await _db.SaveChangesAsync();

        // Notify matching students
        if (request.TargetTagIds.Any())
        {
            await _targeting.CreateNotificationsForMatchingStudentsAsync(
                request.TargetTagIds,
                request.MatchingMode,
                null,
                $"New Assignment: {assignment.Title}",
                $"Assignment '{assignment.Title}' has been posted. Due: {assignment.DueDate:dd MMM yyyy HH:mm} UTC.",
                Priority.High);
        }

        _logger.LogInformation("Assignment '{Title}' created by {UserId}", assignment.Title, createdByUserId);
        return await GetByIdAsync(assignment.Id);
    }

    public async Task<AssignmentDto> GetByIdAsync(Guid id, Guid? studentId = null)
    {
        var a = await _db.Assignments
            .AsNoTracking()
            .Include(x => x.Creator)
            .Include(x => x.AssignmentTags).ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Assignment not found.");

        var dto = MapAssignment(a);

        if (studentId.HasValue)
        {
            var sub = await _db.AssignmentSubmissions
                .AsNoTracking()
                .Include(s => s.Student).ThenInclude(s => s.User)
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == studentId.Value);
            if (sub is not null) dto.MySubmission = MapSubmission(sub, a.Title);
        }
        return dto;
    }

    public async Task<PagedResponse<AssignmentDto>> GetAllAsync(int page, int pageSize)
    {
        var q = _db.Assignments.AsNoTracking()
            .Include(a => a.Creator)
            .Include(a => a.AssignmentTags).ThenInclude(at => at.Tag)
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.DueDate);

        var total = await q.CountAsync();
        var items = await q.Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync();
        return PagedResponse<AssignmentDto>.Create(items.Select(a => MapAssignment(a)), total, page, pageSize);
    }

    public async Task<PagedResponse<AssignmentDto>> GetForStudentAsync(
        Guid studentId, int page, int pageSize, bool pendingOnly = false)
    {
        // Get the tag IDs this student has
        var studentTagIds = await _db.StudentTags
            .Where(st => st.StudentId == studentId)
            .Select(st => st.TagId)
            .ToListAsync();

        // Assignments targeting this student: their tags match (ANY) OR no tags (broadcast)
        var q = _db.Assignments
            .AsNoTracking()
            .Include(a => a.Creator)
            .Include(a => a.AssignmentTags).ThenInclude(at => at.Tag)
            .Include(a => a.Submissions.Where(s => s.StudentId == studentId))
            .Where(a => a.IsActive && (
                !a.AssignmentTags.Any() ||
                a.AssignmentTags.Any(at => studentTagIds.Contains(at.TagId))
            ));

        if (pendingOnly)
            q = q.Where(a => !a.Submissions.Any(s => s.StudentId == studentId));

        q = q.OrderBy(a => a.DueDate);
        var total = await q.CountAsync();
        var items = await q.Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync();

        var dtos = items.Select(a =>
        {
            var dto = MapAssignment(a);
            var sub = a.Submissions.FirstOrDefault();
            if (sub is not null) dto.MySubmission = MapSubmission(sub, a.Title);
            return dto;
        });
        return PagedResponse<AssignmentDto>.Create(dtos, total, page, pageSize);
    }

    public async Task<AssignmentDto> UpdateAsync(
        Guid id, UpdateAssignmentRequest request, Guid requestingUserId)
    {
        var a = await _db.Assignments.FindAsync(id)
            ?? throw new KeyNotFoundException("Assignment not found.");
        if (a.CreatedBy != requestingUserId)
        {
            var user = await _db.Users.FindAsync(requestingUserId);
            if (user?.Role != UserRole.Admin) throw new UnauthorizedAccessException("Access denied.");
        }
        if (request.Title             is not null) a.Title             = request.Title.Trim();
        if (request.Description       is not null) a.Description       = request.Description.Trim();
        if (request.DueDate           is not null) a.DueDate           = request.DueDate.Value;
        if (request.MaximumMarks      is not null) a.MaximumMarks      = request.MaximumMarks.Value;
        if (request.AllowResubmission is not null) a.AllowResubmission = request.AllowResubmission.Value;
        if (request.Status            is not null) a.Status            = request.Status.Value;
        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task DeleteAsync(Guid id)
    {
        var a = await _db.Assignments.FindAsync(id)
            ?? throw new KeyNotFoundException("Assignment not found.");
        a.IsActive = false;
        await _db.SaveChangesAsync();
    }

    // ─── Submissions (Phase 9) ────────────────────────────────────────────────

    public async Task<SubmissionDto> SubmitAsync(
        Guid assignmentId, Guid studentId, SubmitAssignmentRequest request)
    {
        var assignment = await _db.Assignments.FindAsync(assignmentId)
            ?? throw new KeyNotFoundException("Assignment not found.");

        if (!assignment.IsActive || assignment.Status == AssignmentStatus.Closed)
            throw new InvalidOperationException("This assignment is no longer accepting submissions.");

        // Check existing submission
        var existing = await _db.AssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId);

        if (existing is not null)
        {
            if (!assignment.AllowResubmission)
                throw new InvalidOperationException(
                    "You have already submitted this assignment. Resubmission is not allowed.");
            return await ResubmitAsync(assignmentId, studentId, request);
        }

        // Validate Google Drive URL
        if (!_drive.ValidateUrl(request.GoogleDriveUrl))
            throw new ArgumentException(
                "Invalid Google Drive URL. Accepted: drive.google.com, docs.google.com, sheets.google.com, slides.google.com");

        var resourceId   = _drive.ExtractResourceId(request.GoogleDriveUrl);
        var resourceType = _drive.GetResourceType(request.GoogleDriveUrl);

        // Determine on-time vs late — server timestamp, never client-provided
        var submittedAt = DateTime.UtcNow;
        var status = submittedAt <= assignment.DueDate
            ? SubmissionStatus.Submitted
            : SubmissionStatus.Late;

        var sub = new AssignmentSubmission
        {
            Id             = Guid.NewGuid(),
            AssignmentId   = assignmentId,
            StudentId      = studentId,
            GoogleDriveUrl = request.GoogleDriveUrl.Trim(),
            GoogleDriveId  = resourceId,
            ResourceType   = resourceType,
            SubmittedAt    = submittedAt,
            UpdatedAt      = submittedAt,
            Status         = status
        };
        await _db.AssignmentSubmissions.AddAsync(sub);
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Assignment {Id} submitted by student {StudentId}. Status: {Status}",
            assignmentId, studentId, status);

        return await GetSubmissionByIdAsync(sub.Id);
    }

    public async Task<SubmissionDto> ResubmitAsync(
        Guid assignmentId, Guid studentId, SubmitAssignmentRequest request)
    {
        var assignment = await _db.Assignments.FindAsync(assignmentId)
            ?? throw new KeyNotFoundException("Assignment not found.");

        if (!assignment.AllowResubmission)
            throw new InvalidOperationException("Resubmission is not allowed for this assignment.");

        var sub = await _db.AssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId)
            ?? throw new KeyNotFoundException("No existing submission found to resubmit.");

        if (!_drive.ValidateUrl(request.GoogleDriveUrl))
            throw new ArgumentException("Invalid Google Drive URL.");

        sub.GoogleDriveUrl = request.GoogleDriveUrl.Trim();
        sub.GoogleDriveId  = _drive.ExtractResourceId(request.GoogleDriveUrl);
        sub.ResourceType   = _drive.GetResourceType(request.GoogleDriveUrl);
        sub.UpdatedAt      = DateTime.UtcNow;
        sub.Status = sub.UpdatedAt <= assignment.DueDate
            ? SubmissionStatus.Resubmitted
            : SubmissionStatus.Late;

        await _db.SaveChangesAsync();
        return await GetSubmissionByIdAsync(sub.Id);
    }

    public async Task<SubmissionDto> GradeAsync(
        Guid submissionId, GradeSubmissionRequest request, Guid gradedByUserId)
    {
        var sub = await _db.AssignmentSubmissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new KeyNotFoundException("Submission not found.");

        if (request.Marks > sub.Assignment.MaximumMarks)
            throw new ArgumentException(
                $"Marks ({request.Marks}) cannot exceed maximum ({sub.Assignment.MaximumMarks}).");

        sub.Marks           = request.Marks;
        sub.TeacherFeedback = request.Feedback?.Trim();
        sub.GradedAt        = DateTime.UtcNow;
        sub.GradedBy        = gradedByUserId;
        sub.Status          = SubmissionStatus.Graded;
        await _db.SaveChangesAsync();
        return await GetSubmissionByIdAsync(submissionId);
    }

    public async Task<List<SubmissionDto>> GetSubmissionsForAssignmentAsync(Guid assignmentId)
    {
        var assignment = await _db.Assignments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == assignmentId)
            ?? throw new KeyNotFoundException("Assignment not found.");

        var subs = await _db.AssignmentSubmissions
            .AsNoTracking()
            .Include(s => s.Student).ThenInclude(s => s.User)
            .Where(s => s.AssignmentId == assignmentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();

        return subs.Select(s => MapSubmission(s, assignment.Title)).ToList();
    }

    public async Task<SubmissionDto?> GetStudentSubmissionAsync(Guid assignmentId, Guid studentId)
    {
        var a = await _db.Assignments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == assignmentId);
        var sub = await _db.AssignmentSubmissions
            .AsNoTracking()
            .Include(s => s.Student).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId);
        return sub is null ? null : MapSubmission(sub, a?.Title ?? string.Empty);
    }

    public async Task<SubmissionDto> GetSubmissionByIdAsync(Guid submissionId)
    {
        var sub = await _db.AssignmentSubmissions
            .AsNoTracking()
            .Include(s => s.Student).ThenInclude(s => s.User)
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new KeyNotFoundException("Submission not found.");
        return MapSubmission(sub, sub.Assignment.Title);
    }

    public async Task<string> GetSubmissionOpenUrlAsync(Guid submissionId, Guid requestingUserId)
    {
        var sub = await _db.AssignmentSubmissions
            .AsNoTracking()
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new KeyNotFoundException("Submission not found.");

        // Verify requesting user is the teacher/creator of the assignment or admin
        var user = await _db.Users.FindAsync(requestingUserId);
        if (user is null) throw new UnauthorizedAccessException("Access denied.");

        var isAdmin   = user.Role == UserRole.Admin;
        var isCreator = sub.Assignment.CreatedBy == requestingUserId;
        var isTeacher = user.Role == UserRole.Teacher;

        if (!isAdmin && !isCreator && !isTeacher)
            throw new UnauthorizedAccessException("Only the assignment creator or admin can open submissions.");

        // Return the stored Google Drive URL — never bypass Drive permissions
        return sub.GoogleDriveUrl;
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private AssignmentDto MapAssignment(Assignment a) => new()
    {
        Id              = a.Id,
        Title           = a.Title,
        Description     = a.Description,
        Subject         = a.Subject,
        CreatedBy       = a.CreatedBy,
        CreatedByName   = a.Creator?.Name ?? string.Empty,
        DueDate         = a.DueDate,
        MaximumMarks    = a.MaximumMarks,
        MatchingMode    = a.MatchingMode.ToString(),
        AllowResubmission = a.AllowResubmission,
        Status          = a.Status.ToString(),
        IsActive        = a.IsActive,
        TargetTagNames  = a.AssignmentTags?.Select(at => at.Tag?.Name ?? "").ToList() ?? new(),
        CreatedAt       = a.CreatedAt
    };

    private SubmissionDto MapSubmission(AssignmentSubmission s, string assignmentTitle)
    {
        var viewUrl    = s.GoogleDriveId is not null
            ? _drive.BuildViewUrl(s.GoogleDriveId, s.ResourceType)
            : s.GoogleDriveUrl;
        var previewUrl = s.GoogleDriveId is not null
            ? _drive.BuildPreviewUrl(s.GoogleDriveId, s.ResourceType)
            : s.GoogleDriveUrl;

        return new SubmissionDto
        {
            Id              = s.Id,
            AssignmentId    = s.AssignmentId,
            AssignmentTitle = assignmentTitle,
            StudentId       = s.StudentId,
            StudentName     = s.Student?.User?.Name ?? string.Empty,
            RollNumber      = s.Student?.RollNumber ?? string.Empty,
            GoogleDriveUrl  = s.GoogleDriveUrl,
            GoogleDriveId   = s.GoogleDriveId,
            ResourceType    = s.ResourceType.ToString(),
            SubmittedAt     = s.SubmittedAt,
            Status          = s.Status.ToString(),
            Marks           = s.Marks,
            TeacherFeedback = s.TeacherFeedback,
            GradedAt        = s.GradedAt,
            ViewUrl         = viewUrl,
            PreviewUrl      = previewUrl
        };
    }
}
