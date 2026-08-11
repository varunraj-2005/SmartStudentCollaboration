using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Teacher;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class TeacherService : ITeacherService
{
    private readonly ApplicationDbContext _db;
    public TeacherService(ApplicationDbContext db) => _db = db;

    public async Task<TeacherProfileDto> GetProfileAsync(Guid teacherProfileId)
    {
        var tp = await Load(q => q.FirstOrDefaultAsync(t => t.Id == teacherProfileId))
            ?? throw new KeyNotFoundException("Teacher profile not found.");
        return Map(tp);
    }

    public async Task<TeacherProfileDto> GetProfileByUserIdAsync(Guid userId)
    {
        var tp = await Load(q => q.FirstOrDefaultAsync(t => t.UserId == userId))
            ?? throw new KeyNotFoundException("Teacher profile not found.");
        return Map(tp);
    }

    public async Task<List<TeacherProfileDto>> GetAllTeachersAsync() =>
        await _db.TeacherProfiles.AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Department)
            .Where(t => t.User.IsActive)
            .OrderBy(t => t.User.Name)
            .Select(t => new TeacherProfileDto
            {
                Id             = t.Id,
                UserId         = t.UserId,
                Name           = t.User.Name,
                Email          = t.User.Email,
                EmployeeId     = t.EmployeeId,
                DepartmentId   = t.DepartmentId,
                DepartmentName = t.Department.Name,
                Designation    = t.Designation,
                CreatedAt      = t.CreatedAt
            }).ToListAsync();

    public async Task<TeacherProfileDto> UpdateProfileAsync(
        Guid teacherProfileId, UpdateTeacherProfileRequest request, Guid requestingUserId)
    {
        var tp = await _db.TeacherProfiles
            .Include(t => t.User)
            .Include(t => t.Department)
            .FirstOrDefaultAsync(t => t.Id == teacherProfileId)
            ?? throw new KeyNotFoundException("Teacher profile not found.");

        // Only the teacher themselves or an admin
        if (tp.UserId != requestingUserId)
        {
            var requester = await _db.Users.FindAsync(requestingUserId);
            if (requester?.Role != UserRole.Admin)
                throw new UnauthorizedAccessException("Access denied.");
        }

        if (request.Designation   is not null) tp.Designation   = request.Designation;
        if (request.DepartmentId  is not null)
        {
            if (!await _db.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.IsActive))
                throw new KeyNotFoundException("Department not found.");
            tp.DepartmentId = request.DepartmentId.Value;
        }
        await _db.SaveChangesAsync();
        return Map(tp);
    }

    public async Task<TeacherStatsDto> GetTeacherStatsAsync(Guid teacherUserId)
    {
        var totalStudentsCount = await _db.StudentProfiles
            .AsNoTracking()
            .Where(s => s.User.IsActive)
            .CountAsync();

        var assignments = await _db.Assignments
            .AsNoTracking()
            .Where(a => a.CreatedBy == teacherUserId && a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var submissions = await _db.AssignmentSubmissions
            .AsNoTracking()
            .Where(s => assignmentIds.Contains(s.AssignmentId))
            .ToListAsync();

        var pendingAssignmentsSummary = new List<PendingSubmissionSummaryDto>();
        int totalPendingSubmissions = 0;
        int totalSubmissionsReceived = submissions.Count;

        foreach (var a in assignments)
        {
            int submittedCount = submissions.Count(s => s.AssignmentId == a.Id);
            int pendingCount = Math.Max(0, totalStudentsCount - submittedCount);
            totalPendingSubmissions += pendingCount;

            pendingAssignmentsSummary.Add(new PendingSubmissionSummaryDto
            {
                AssignmentId = a.Id,
                Title = a.Title,
                Subject = a.Subject,
                DueDate = a.DueDate,
                TotalStudentsTargeted = totalStudentsCount,
                SubmittedCount = submittedCount,
                PendingCount = pendingCount
            });
        }

        var announcements = await _db.Announcements
            .AsNoTracking()
            .Where(a => a.CreatedBy == teacherUserId && a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        var announcementIds = announcements.Select(a => a.Id).ToList();
        var notifications = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AnnouncementId.HasValue && announcementIds.Contains(n.AnnouncementId.Value))
            .ToListAsync();

        var unviewedMessagesSummary = new List<UnviewedMessageSummaryDto>();
        int totalUnviewedMessages = 0;
        int totalStudentsReached = notifications.Count;

        foreach (var ann in announcements)
        {
            var annNotifications = notifications.Where(n => n.AnnouncementId == ann.Id).ToList();
            int readCount = annNotifications.Count(n => n.IsRead);
            int unviewedCount = annNotifications.Count(n => !n.IsRead);
            totalUnviewedMessages += unviewedCount;

            unviewedMessagesSummary.Add(new UnviewedMessageSummaryDto
            {
                AnnouncementId = ann.Id,
                Title = ann.Title,
                CreatedAt = ann.CreatedAt,
                TotalStudentsReached = annNotifications.Count,
                ReadCount = readCount,
                UnviewedCount = unviewedCount
            });
        }

        int customTagsCount = await _db.Tags
            .AsNoTracking()
            .Where(t => t.CreatedBy == teacherUserId && t.IsActive)
            .CountAsync();

        return new TeacherStatsDto
        {
            ActiveAssignmentsCount = assignments.Count,
            TotalSubmissionsReceivedCount = totalSubmissionsReceived,
            StudentsPendingSubmissionCount = totalPendingSubmissions,
            TotalMessagesSentCount = announcements.Count,
            UnviewedMessagesCount = totalUnviewedMessages,
            TotalStudentsReachedByMessages = totalStudentsReached,
            CustomTagsCount = customTagsCount,
            PendingAssignmentsSummary = pendingAssignmentsSummary,
            UnviewedMessagesSummary = unviewedMessagesSummary
        };
    }

    private Task<TeacherProfile?> Load(
        Func<IQueryable<TeacherProfile>, Task<TeacherProfile?>> query) =>
        query(_db.TeacherProfiles.AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Department));

    private static TeacherProfileDto Map(TeacherProfile t) => new()
    {
        Id             = t.Id,
        UserId         = t.UserId,
        Name           = t.User.Name,
        Email          = t.User.Email,
        EmployeeId     = t.EmployeeId,
        DepartmentId   = t.DepartmentId,
        DepartmentName = t.Department?.Name ?? string.Empty,
        Designation    = t.Designation,
        CreatedAt      = t.CreatedAt
    };
}
