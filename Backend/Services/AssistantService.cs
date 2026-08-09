using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VSBians.API.Configuration;
using VSBians.API.Data;
using VSBians.API.DTOs.AI;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class AssistantService : IAssistantService
{
    private readonly ApplicationDbContext _context;
    private readonly AiSettings _aiSettings;
    private readonly ILogger<AssistantService> _logger;

    public AssistantService(ApplicationDbContext context, IOptions<AiSettings> aiSettings, ILogger<AssistantService> logger)
    {
        _context = context;
        _aiSettings = aiSettings.Value;
        _logger = logger;
    }

    public async Task<string> AnswerStudentQuestionAsync(Guid studentId, string question)
    {
        var lowerQ = question.ToLower();
        if (lowerQ.Contains("assignment")) return "Visit assignments to see pending work.";
        if (lowerQ.Contains("event")) return "Check upcoming events on your dashboard.";
        if (lowerQ.Contains("help")) return "I can help with assignments, events, tasks, and career guidance.";
        return $"Hello! I'm your VSBians AI assistant. How can I help?";
    }

    public async Task<DailyPlanDto> GetDailyPlanAsync(Guid studentId)
    {
        var now = DateTime.UtcNow.Date;
        var tomorrow = now.AddDays(1);
        var items = new List<DailyPlanItemDto>();

        var tasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue && t.DueDate.Value >= now && t.DueDate.Value < tomorrow)
            .OrderByDescending(t => t.Priority)
            .ToListAsync();

        foreach (var task in tasks)
        {
            items.Add(new DailyPlanItemDto
            {
                Title = task.Title,
                Description = task.Description,
                Type = "Task",
                Priority = task.Priority.ToString(),
                DueTime = task.DueDate,
                PriorityScore = 70
            });
        }

        return new DailyPlanDto
        {
            PrioritizedTasks = items,
            Summary = $"You have {items.Count} tasks today.",
            GeneratedAt = DateTime.UtcNow
        };
    }

    public async Task<UpcomingActivitiesDto> GetUpcomingActivitiesAsync(Guid studentId, int daysAhead = 7)
    {
        var now = DateTime.UtcNow;
        var future = now.AddDays(daysAhead);
        var activities = new List<UpcomingActivityDto>();

        var tasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue && t.DueDate.Value >= now && t.DueDate.Value <= future)
            .OrderBy(t => t.DueDate)
            .ToListAsync();

        foreach (var task in tasks)
        {
            var days = (int)(task.DueDate.Value.Date - now.Date).TotalDays;
            activities.Add(new UpcomingActivityDto
            {
                Title = task.Title,
                Type = "Task",
                DueDate = task.DueDate.Value,
                Description = task.Description,
                DaysUntilDue = days
            });
        }

        return new UpcomingActivitiesDto { Activities = activities, RetrievedAt = DateTime.UtcNow };
    }

    public async Task<PriorityRecommendationDto> GetPriorityRecommendationsAsync(Guid studentId)
    {
        var recs = new List<PriorityItemDto>();
        var now = DateTime.UtcNow;

        var overdue = await _context.StudentTasks
            .Where(t => t.StudentId == studentId && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue && t.DueDate < now)
            .CountAsync();

        if (overdue > 0)
        {
            recs.Add(new PriorityItemDto
            {
                ItemTitle = $"{overdue} overdue task(s)",
                ItemType = "Overdue",
                Reason = "Complete these immediately",
                PriorityScore = 100
            });
        }

        return new PriorityRecommendationDto
        {
            Recommendations = recs,
            Summary = "Focus on urgent items first.",
            GeneratedAt = DateTime.UtcNow
        };
    }
}
