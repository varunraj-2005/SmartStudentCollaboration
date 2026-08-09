using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Dashboard;
using VSBians.API.DTOs.Notification;
using VSBians.API.DTOs.Task;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(ApplicationDbContext context, ILogger<DashboardService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StudentDashboardDto> GetStudentDashboardAsync(Guid studentId)
    {
        var dashboard = new StudentDashboardDto();

        // Get student profile
        var student = await _context.StudentProfiles
            .Include(s => s.User)
            .Include(s => s.Department)
            .FirstOrDefaultAsync(s => s.UserId == studentId);

        if (student != null)
        {
            dashboard.Profile = new StudentProfileSummaryDto
            {
                Id = student.UserId,
                Name = student.User?.Name ?? "Unknown",
                Email = student.User?.Email ?? "",
                Department = student.Department?.Name ?? "Unknown",
                Year = student.Year.ToString(),
                RollNumber = student.RollNumber ?? "N/A"
            };
        }

        // Get student tags
        dashboard.Tags = await _context.StudentTags
            .Where(st => st.StudentId == studentId)
            .Include(st => st.Tag)
            .Select(st => st.Tag.Name)
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        var nextWeek = today.AddDays(7);

        // Get today's tasks
        var todaysTasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId
                && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue
                && t.DueDate >= today
                && t.DueDate < tomorrow)
            .ToListAsync();

        dashboard.TodaysTasks = todaysTasks.Select(MapTaskToDto).ToList();

        // Get overdue tasks
        var overdueTasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId
                && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue
                && t.DueDate < today)
            .OrderBy(t => t.DueDate)
            .Take(5)
            .ToListAsync();

        dashboard.OverdueTasks = overdueTasks.Select(MapTaskToDto).ToList();

        // Get student tag IDs for filtering
        var studentTagIds = await _context.StudentTags
            .Where(st => st.StudentId == studentId)
            .Select(st => st.TagId)
            .ToListAsync();

        // Get upcoming assignments (next 7 days)
        var upcomingAssignments = await _context.Assignments
            .Include(a => a.AssignmentTags)
            .Where(a => a.DueDate != null
                && a.DueDate >= today
                && a.DueDate <= nextWeek
                && a.IsActive)
            .OrderBy(a => a.DueDate)
            .Take(5)
            .ToListAsync();

        foreach (var assignment in upcomingAssignments)
        {
            if (!assignment.AssignmentTags.Any() || assignment.AssignmentTags.Any(at => studentTagIds.Contains(at.TagId)))
            {
                var submitted = await _context.AssignmentSubmissions
                    .FirstOrDefaultAsync(s => s.AssignmentId == assignment.Id && s.StudentId == studentId);

                dashboard.UpcomingAssignments.Add(new AssignmentSummaryDto
                {
                    Id = assignment.Id,
                    Title = assignment.Title,
                    Subject = assignment.Subject,
                    DueDate = assignment.DueDate,
                    IsOverdue = assignment.DueDate < today,
                    Status = submitted?.Status.ToString() ?? "Pending"
                });
            }
        }

        // Get upcoming events (next 7 days)
        var upcomingEvents = await _context.Events
            .Where(e => e.StartDateTime >= today
                && e.StartDateTime <= nextWeek
                && e.IsActive)
            .OrderBy(e => e.StartDateTime)
            .Take(5)
            .ToListAsync();

        foreach (var @event in upcomingEvents)
        {
            var isRegistered = await _context.EventRegistrations
                .AnyAsync(er => er.EventId == @event.Id && er.StudentId == studentId);

            dashboard.UpcomingEvents.Add(new EventSummaryDto
            {
                Id = @event.Id,
                Title = @event.Title,
                StartDateTime = @event.StartDateTime,
                EventType = @event.EventType.ToString(),
                IsRegistered = isRegistered
            });
        }

        // Get recent notifications
        var recentNotifications = await _context.Notifications
            .Where(n => n.UserId == studentId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .ToListAsync();

        dashboard.RecentNotifications = recentNotifications.Select(MapNotificationToDto).ToList();

        // Get unread notification count
        dashboard.UnreadNotificationCount = await _context.Notifications
            .Where(n => n.UserId == studentId && !n.IsRead)
            .CountAsync();

        // Get important announcements (high priority, recent)
        var importantAnnouncements = await _context.Announcements
            .Where(a => (a.Priority == Priority.High || a.Priority == Priority.Urgent) && a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .Take(3)
            .ToListAsync();

        foreach (var announcement in importantAnnouncements)
        {
            var hasNotification = await _context.Notifications
                .AnyAsync(n => n.UserId == studentId && n.AnnouncementId == announcement.Id);

            dashboard.ImportantAnnouncements.Add(new AnnouncementSummaryDto
            {
                Id = announcement.Id,
                Title = announcement.Title,
                Priority = announcement.Priority.ToString(),
                CreatedAt = announcement.CreatedAt,
                IsRead = hasNotification
            });
        }

        // Get relevant placement opportunities
        var relevantPlacements = await _context.PlacementOpportunities
            .Where(p => p.IsActive && (!p.ApplicationDeadline.HasValue || p.ApplicationDeadline > today))
            .Include(p => p.PlacementTags)
            .OrderByDescending(p => p.CreatedAt)
            .Take(3)
            .ToListAsync();

        foreach (var placement in relevantPlacements)
        {
            var placementTagIds = placement.PlacementTags.Select(pt => pt.TagId).ToList();

            // Check if student matches all required tags
            if (placementTagIds.Count > 0 && placementTagIds.All(tagId => studentTagIds.Contains(tagId)))
            {
                dashboard.RelevantPlacements.Add(new PlacementSummaryDto
                {
                    Id = placement.Id,
                    CompanyName = placement.CompanyName,
                    JobRole = placement.JobRole,
                    ApplicationDeadline = placement.ApplicationDeadline ?? DateTime.UtcNow.AddDays(30),
                    Package = placement.Package
                });
            }
        }

        // Generate daily recommendation
        dashboard.DailyRecommendation = GenerateDailyRecommendation(
            dashboard.OverdueTasks.Count,
            dashboard.TodaysTasks.Count,
            dashboard.UpcomingAssignments.Count,
            dashboard.UnreadNotificationCount);

        dashboard.LastUpdated = DateTime.UtcNow;

        _logger.LogInformation("Dashboard retrieved for student {StudentId}", studentId);

        return dashboard;
    }

    private TaskDto MapTaskToDto(StudentTask task)
    {
        return new TaskDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            SourceType = task.SourceType.ToString(),
            Priority = task.Priority.ToString(),
            Status = task.Status.ToString(),
            DueDate = task.DueDate,
            CreatedAt = task.CreatedAt,
            CompletedAt = task.CompletedAt
        };
    }

    private NotificationDto MapNotificationToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            Title = notification.Title,
            Message = notification.Message,
            Priority = notification.Priority.ToString(),
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
            DeliveryType = notification.DeliveryType.ToString()
        };
    }

    private DailyRecommendationDto GenerateDailyRecommendation(int overdueCount, int todayCount, int upcomingCount, int unreadCount)
    {
        var recommendation = new DailyRecommendationDto();

        if (overdueCount > 0)
        {
            recommendation.Heading = "⚠️ Action Required";
            recommendation.Items.Add($"You have {overdueCount} overdue task(s). Please complete them immediately.");
        }
        else if (todayCount > 0)
        {
            recommendation.Heading = "📋 Today's Focus";
            recommendation.Items.Add($"You have {todayCount} task(s) due today. Start with the highest priority ones.");
        }
        else if (upcomingCount > 0)
        {
            recommendation.Heading = "📅 Upcoming Deadlines";
            recommendation.Items.Add($"You have {upcomingCount} assignments coming up. Plan ahead to avoid rush.");
        }
        else
        {
            recommendation.Heading = "✅ All Caught Up";
            recommendation.Items.Add("Great job! No urgent tasks or assignments. Keep up the good work!");
        }

        if (unreadCount > 0)
        {
            recommendation.Items.Add($"You have {unreadCount} unread notification(s). Check them out.");
        }

        return recommendation;
    }
}
