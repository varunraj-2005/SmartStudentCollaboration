using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Announcement;
using VSBians.API.DTOs.Common;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class AnnouncementService : IAnnouncementService
{
    private readonly ApplicationDbContext _db;
    private readonly ITargetingService _targeting;
    private readonly ILogger<AnnouncementService> _logger;

    public AnnouncementService(
        ApplicationDbContext db,
        ITargetingService targeting,
        ILogger<AnnouncementService> logger)
    {
        _db        = db;
        _targeting = targeting;
        _logger    = logger;
    }

    public async Task<CreateAnnouncementResponse> CreateAsync(
        CreateAnnouncementRequest request, Guid createdByUserId)
    {
        var announcement = new Announcement
        {
            Id            = Guid.NewGuid(),
            Title         = request.Title.Trim(),
            Message       = request.Message.Trim(),
            Category      = request.Category,
            Priority      = request.Priority,
            CreatedBy     = createdByUserId,
            MatchingMode  = request.MatchingMode,
            ActionRequired = request.ActionRequired,
            Deadline      = request.Deadline,
            ExpiryDate    = request.ExpiryDate,
            IsActive      = true
        };
        await _db.Announcements.AddAsync(announcement);

        // Attach target tags
        foreach (var tagId in request.TargetTagIds.Distinct())
        {
            await _db.AnnouncementTags.AddAsync(new AnnouncementTag
            {
                AnnouncementId = announcement.Id,
                TagId          = tagId
            });
        }
        await _db.SaveChangesAsync();

        // Fanout personalized notifications to matching students
        int notifCount = 0;
        if (request.TargetTagIds.Any())
        {
            notifCount = await _targeting.CreateNotificationsForMatchingStudentsAsync(
                request.TargetTagIds,
                request.MatchingMode,
                announcement.Id,
                announcement.Title,
                announcement.Message,
                announcement.Priority);
        }

        _logger.LogInformation(
            "Announcement '{Title}' created. {Count} students notified.", announcement.Title, notifCount);

        var dto = await GetByIdAsync(announcement.Id);
        return new CreateAnnouncementResponse
        {
            Announcement          = dto,
            StudentsReached       = notifCount,
            NotificationsCreated  = notifCount
        };
    }

    public async Task<AnnouncementDto> GetByIdAsync(Guid id)
    {
        var a = await _db.Announcements
            .AsNoTracking()
            .Include(x => x.Creator)
            .Include(x => x.AnnouncementTags).ThenInclude(at => at.Tag)
            .Include(x => x.Notifications)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Announcement not found.");
        return Map(a);
    }

    public async Task<PagedResponse<AnnouncementDto>> GetAllAsync(
        int page, int pageSize, bool activeOnly = true)
    {
        var q = _db.Announcements
            .AsNoTracking()
            .Include(a => a.Creator)
            .Include(a => a.AnnouncementTags).ThenInclude(at => at.Tag)
            .Include(a => a.Notifications)
            .AsQueryable();

        if (activeOnly) q = q.Where(a => a.IsActive);
        var total = await q.CountAsync();
        var skip  = (Math.Max(1, page) - 1) * pageSize;
        var items = await q.OrderByDescending(a => a.CreatedAt)
            .Skip(skip).Take(pageSize)
            .ToListAsync();

        return PagedResponse<AnnouncementDto>.Create(items.Select(Map), total, page, pageSize);
    }

    public async Task<PagedResponse<AnnouncementDto>> GetForStudentAsync(
        Guid studentId, int page, int pageSize)
    {
        // Return announcements where the student has a notification
        var q = _db.Notifications
            .AsNoTracking()
            .Include(n => n.Announcement)
                .ThenInclude(a => a!.Creator)
            .Include(n => n.Announcement)
                .ThenInclude(a => a!.AnnouncementTags)
                    .ThenInclude(at => at.Tag)
            .Include(n => n.Announcement)
                .ThenInclude(a => a!.Notifications)
            .Where(n => n.UserId == (
                _db.StudentProfiles
                    .Where(s => s.Id == studentId)
                    .Select(s => s.UserId)
                    .FirstOrDefault())
                && n.Announcement != null
                && n.Announcement!.IsActive);

        var total = await q.CountAsync();
        var skip  = (Math.Max(1, page) - 1) * pageSize;
        var items = await q.OrderByDescending(n => n.CreatedAt)
            .Skip(skip).Take(pageSize)
            .Select(n => n.Announcement!)
            .ToListAsync();

        return PagedResponse<AnnouncementDto>.Create(items.Select(Map), total, page, pageSize);
    }

    public async Task<AnnouncementDto> UpdateAsync(
        Guid id, UpdateAnnouncementRequest request, Guid requestingUserId)
    {
        var a = await _db.Announcements.FindAsync(id)
            ?? throw new KeyNotFoundException("Announcement not found.");

        // Creator or admin can update
        if (a.CreatedBy != requestingUserId)
        {
            var requester = await _db.Users.FindAsync(requestingUserId);
            if (requester?.Role != UserRole.Admin)
                throw new UnauthorizedAccessException("Access denied.");
        }

        if (request.Title          is not null) a.Title          = request.Title.Trim();
        if (request.Message        is not null) a.Message        = request.Message.Trim();
        if (request.Category       is not null) a.Category       = request.Category.Value;
        if (request.Priority       is not null) a.Priority       = request.Priority.Value;
        if (request.ActionRequired is not null) a.ActionRequired = request.ActionRequired.Value;
        if (request.Deadline       is not null) a.Deadline       = request.Deadline;
        if (request.ExpiryDate     is not null) a.ExpiryDate     = request.ExpiryDate;
        if (request.IsActive       is not null) a.IsActive       = request.IsActive.Value;

        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task DeleteAsync(Guid id, Guid requestingUserId)
    {
        var a = await _db.Announcements.FindAsync(id)
            ?? throw new KeyNotFoundException("Announcement not found.");
        a.IsActive = false;
        await _db.SaveChangesAsync();
    }

    public async Task<AnnouncementStatsDto> GetStatsAsync(Guid id)
    {
        var a = await _db.Announcements
            .AsNoTracking()
            .Include(x => x.AnnouncementTags).ThenInclude(at => at.Tag)
            .Include(x => x.Notifications)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Announcement not found.");

        var notifs      = a.Notifications.ToList();
        var readCount   = notifs.Count(n => n.IsRead);
        var unreadCount = notifs.Count(n => !n.IsRead);

        return new AnnouncementStatsDto
        {
            AnnouncementId  = a.Id,
            Title           = a.Title,
            TargetTagNames  = a.AnnouncementTags.Select(at => at.Tag.Name).ToList(),
            MatchingMode    = a.MatchingMode.ToString(),
            StudentsReached = notifs.Count,
            ReadCount       = readCount,
            UnreadCount     = unreadCount
        };
    }

    private static AnnouncementDto Map(Announcement a) => new()
    {
        Id              = a.Id,
        Title           = a.Title,
        Message         = a.Message,
        Category        = a.Category.ToString(),
        Priority        = a.Priority.ToString(),
        CreatedBy       = a.CreatedBy,
        CreatedByName   = a.Creator?.Name ?? string.Empty,
        CreatedAt       = a.CreatedAt,
        ExpiryDate      = a.ExpiryDate,
        Deadline        = a.Deadline,
        ActionRequired  = a.ActionRequired,
        MatchingMode    = a.MatchingMode.ToString(),
        IsActive        = a.IsActive,
        TargetTagNames  = a.AnnouncementTags?.Select(at => at.Tag?.Name ?? "").ToList() ?? new(),
        StudentsReached = a.Notifications?.Count ?? 0
    };
}
