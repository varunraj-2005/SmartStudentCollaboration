using VSBians.API.DTOs.Notification;
using VSBians.API.DTOs.Task;

namespace VSBians.API.DTOs.Dashboard;

public class StudentDashboardDto
{
    public StudentProfileSummaryDto Profile { get; set; } = new();
    public List<string> Tags { get; set; } = new();
    public List<TaskDto> TodaysTasks { get; set; } = new();
    public List<TaskDto> OverdueTasks { get; set; } = new();
    public List<AssignmentSummaryDto> UpcomingAssignments { get; set; } = new();
    public List<EventSummaryDto> UpcomingEvents { get; set; } = new();
    public List<NotificationDto> RecentNotifications { get; set; } = new();
    public int UnreadNotificationCount { get; set; }
    public List<AnnouncementSummaryDto> ImportantAnnouncements { get; set; } = new();
    public List<PlacementSummaryDto> RelevantPlacements { get; set; } = new();
    public DailyRecommendationDto DailyRecommendation { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}

public class StudentProfileSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
}

public class AssignmentSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public bool IsOverdue { get; set; }
    public string Status { get; set; } = string.Empty; // Submitted, Pending, etc.
}

public class EventSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public string EventType { get; set; } = string.Empty;
    public bool IsRegistered { get; set; }
}

public class AnnouncementSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public class PlacementSummaryDto
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string JobRole { get; set; } = string.Empty;
    public DateTime ApplicationDeadline { get; set; }
    public string? Package { get; set; }
}

public class DailyRecommendationDto
{
    public string Heading { get; set; } = string.Empty;
    public List<string> Items { get; set; } = new();
}
