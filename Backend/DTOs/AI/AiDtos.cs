namespace VSBians.API.DTOs.AI;

public class AiQuestionRequest
{
    public string Question { get; set; } = string.Empty;
}

public class AiAnswerResponse
{
    public string Answer { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
}

public class DailyPlanItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Task, Assignment, Event, etc.
    public DateTime? DueTime { get; set; }
    public int PriorityScore { get; set; }
}

public class DailyPlanDto
{
    public List<DailyPlanItemDto> PrioritizedTasks { get; set; } = new();
    public string Summary { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
}

public class UpcomingActivityDto
{
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Assignment, Event, Deadline, etc.
    public DateTime DueDate { get; set; }
    public string? Description { get; set; }
    public int DaysUntilDue { get; set; }
}

public class UpcomingActivitiesDto
{
    public List<UpcomingActivityDto> Activities { get; set; } = new();
    public DateTime RetrievedAt { get; set; }
}

public class PriorityItemDto
{
    public string ItemTitle { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int PriorityScore { get; set; }
}

public class PriorityRecommendationDto
{
    public List<PriorityItemDto> Recommendations { get; set; } = new();
    public string Summary { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
}
