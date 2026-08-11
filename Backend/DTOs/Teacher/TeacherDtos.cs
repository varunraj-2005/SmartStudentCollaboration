namespace VSBians.API.DTOs.Teacher;

public class TeacherProfileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UpdateTeacherProfileRequest
{
    public string? Designation { get; set; }
    public Guid? DepartmentId { get; set; }
}

public class TeacherStatsDto
{
    public int ActiveAssignmentsCount { get; set; }
    public int TotalSubmissionsReceivedCount { get; set; }
    public int StudentsPendingSubmissionCount { get; set; }
    public int TotalMessagesSentCount { get; set; }
    public int UnviewedMessagesCount { get; set; }
    public int TotalStudentsReachedByMessages { get; set; }
    public int CustomTagsCount { get; set; }
    public List<PendingSubmissionSummaryDto> PendingAssignmentsSummary { get; set; } = new();
    public List<UnviewedMessageSummaryDto> UnviewedMessagesSummary { get; set; } = new();
}

public class PendingSubmissionSummaryDto
{
    public Guid AssignmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int TotalStudentsTargeted { get; set; }
    public int SubmittedCount { get; set; }
    public int PendingCount { get; set; }
}

public class UnviewedMessageSummaryDto
{
    public Guid AnnouncementId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int TotalStudentsReached { get; set; }
    public int ReadCount { get; set; }
    public int UnviewedCount { get; set; }
}
