using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace VSBians.API.Services;

/// <summary>
/// Central tag-matching engine. Implements ALL and ANY modes.
/// This single service is injected everywhere targeting is needed —
/// announcements, events, assignments, placement.
/// </summary>
public class TargetingService : ITargetingService
{
    private readonly ApplicationDbContext _db;

    public TargetingService(ApplicationDbContext db) => _db = db;

    public async Task<List<Guid>> GetMatchingStudentIdsAsync(
        IEnumerable<Guid> tagIds, MatchingMode mode)
    {
        var ids = tagIds.ToList();
        if (!ids.Any()) return new List<Guid>();

        IQueryable<Guid> query;

        if (mode == MatchingMode.All)
        {
            // Student must have ALL tags — count of matching StudentTag rows == number of tags
            query = _db.StudentTags
                .Where(st => ids.Contains(st.TagId))
                .GroupBy(st => st.StudentId)
                .Where(g => g.Count() == ids.Count)
                .Select(g => g.Key);
        }
        else // Any
        {
            // Student must have at least one of the tags
            query = _db.StudentTags
                .Where(st => ids.Contains(st.TagId))
                .Select(st => st.StudentId)
                .Distinct();
        }

        // Only return active students
        var matchingIds = await query.ToListAsync();

        return await _db.StudentProfiles
            .Where(s => matchingIds.Contains(s.Id) && s.User.IsActive)
            .Select(s => s.Id)
            .ToListAsync();
    }

    public async Task<List<MatchedStudent>> GetMatchingStudentsAsync(
        IEnumerable<Guid> tagIds, MatchingMode mode)
    {
        var studentIds = await GetMatchingStudentIdsAsync(tagIds, mode);

        return await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .Where(s => studentIds.Contains(s.Id))
            .Select(s => new MatchedStudent
            {
                StudentId  = s.Id,
                UserId     = s.UserId,
                Name       = s.User.Name,
                Email      = s.User.Email,
                RollNumber = s.RollNumber
            })
            .ToListAsync();
    }

    public async Task<int> CreateNotificationsForMatchingStudentsAsync(
        IEnumerable<Guid> tagIds,
        MatchingMode mode,
        Guid? announcementId,
        string title,
        string message,
        Priority priority)
    {
        var students = await GetMatchingStudentsAsync(tagIds, mode);
        if (!students.Any()) return 0;

        var notifications = students.Select(s => new Notification
        {
            Id             = Guid.NewGuid(),
            UserId         = s.UserId,
            AnnouncementId = announcementId,
            Title          = title,
            Message        = message,
            Priority       = priority,
            DeliveryType   = NotificationDeliveryType.InApp,
            IsRead         = false,
            CreatedAt      = DateTime.UtcNow
        }).ToList();

        await _db.Notifications.AddRangeAsync(notifications);
        await _db.SaveChangesAsync();

        return notifications.Count;
    }
}


// Helper DTO for targeting service
public class MatchedStudent
{
    public Guid StudentId { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? RollNumber { get; set; }
}
