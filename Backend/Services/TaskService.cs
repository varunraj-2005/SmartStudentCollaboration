using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Task;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TaskService> _logger;

    public TaskService(ApplicationDbContext context, ILogger<TaskService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<TaskDto> CreateAsync(Guid studentId, CreateTaskRequest request)
    {
        // Verify student exists
        var student = await _context.StudentProfiles.FindAsync(studentId);
        if (student == null)
            throw new InvalidOperationException($"Student {studentId} not found");

        // Parse priority
        if (!Enum.TryParse<Priority>(request.Priority, ignoreCase: true, out var priority))
            priority = Priority.Medium;

        // Parse source type
        var sourceType = TaskSourceType.Manual;
        if (!string.IsNullOrEmpty(request.SourceType))
        {
            Enum.TryParse<TaskSourceType>(request.SourceType, ignoreCase: true, out sourceType);
        }

        var task = new StudentTask
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Title = request.Title,
            Description = request.Description,
            SourceType = sourceType,
            SourceId = request.SourceId,
            DueDate = request.DueDate,
            Priority = priority,
            Status = StudentTaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudentTasks.Add(task);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Task created: {TaskId} for student {StudentId}", task.Id, studentId);

        return MapToDto(task);
    }

    public async Task<TaskDto?> GetByIdAsync(Guid taskId, Guid studentId)
    {
        var task = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == studentId);

        return task == null ? null : MapToDto(task);
    }

    public async Task<IEnumerable<TaskDto>> GetStudentTasksAsync(Guid studentId, string? status = null)
    {
        var query = _context.StudentTasks
            .Where(t => t.StudentId == studentId)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<StudentTaskStatus>(status, ignoreCase: true, out var parsedStatus))
            {
                query = query.Where(t => t.Status == parsedStatus);
            }
        }

        var tasks = await query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate)
            .ToListAsync();

        return tasks.Select(MapToDto);
    }

    public async Task<IEnumerable<TaskDto>> GetOverdueTasksAsync(Guid studentId)
    {
        var now = DateTime.UtcNow;
        var tasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId
                && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue
                && t.DueDate < now)
            .OrderBy(t => t.DueDate)
            .ToListAsync();

        return tasks.Select(MapToDto);
    }

    public async Task<IEnumerable<TaskDto>> GetUpcomingTasksAsync(Guid studentId, int daysAhead = 7)
    {
        var now = DateTime.UtcNow;
        var futureDate = now.AddDays(daysAhead);

        var tasks = await _context.StudentTasks
            .Where(t => t.StudentId == studentId
                && t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue
                && t.DueDate >= now
                && t.DueDate <= futureDate)
            .OrderBy(t => t.DueDate)
            .ToListAsync();

        return tasks.Select(MapToDto);
    }

    public async Task<TaskDto> UpdateAsync(Guid taskId, Guid studentId, UpdateTaskRequest request)
    {
        var task = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == studentId);

        if (task == null)
            throw new InvalidOperationException($"Task {taskId} not found for student {studentId}");

        if (!string.IsNullOrEmpty(request.Title))
            task.Title = request.Title;

        if (request.Description != null)
            task.Description = request.Description;

        if (request.DueDate.HasValue)
            task.DueDate = request.DueDate.Value;

        if (!string.IsNullOrEmpty(request.Priority))
        {
            if (Enum.TryParse<Priority>(request.Priority, ignoreCase: true, out var priority))
                task.Priority = priority;
        }

        if (!string.IsNullOrEmpty(request.Status))
        {
            if (Enum.TryParse<StudentTaskStatus>(request.Status, ignoreCase: true, out var status))
                task.Status = status;
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Task updated: {TaskId}", taskId);

        return MapToDto(task);
    }

    public async Task<TaskDto> CompleteAsync(Guid taskId, Guid studentId)
    {
        var task = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == studentId);

        if (task == null)
            throw new InvalidOperationException($"Task {taskId} not found");

        task.Status = StudentTaskStatus.Completed;
        task.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Task completed: {TaskId}", taskId);

        return MapToDto(task);
    }

    public async Task DeleteAsync(Guid taskId, Guid studentId)
    {
        var task = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == studentId);

        if (task == null)
            throw new InvalidOperationException($"Task {taskId} not found");

        _context.StudentTasks.Remove(task);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Task deleted: {TaskId}", taskId);
    }

    public async Task CreateFromAssignmentAsync(Guid studentId, Guid assignmentId, string assignmentTitle, DateTime? dueDate)
    {
        // Check if task already exists for this assignment
        var existingTask = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.StudentId == studentId
                && t.SourceType == TaskSourceType.Assignment
                && t.SourceId == assignmentId);

        if (existingTask != null)
            return;

        var task = new StudentTask
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Title = $"Complete Assignment: {assignmentTitle}",
            SourceType = TaskSourceType.Assignment,
            SourceId = assignmentId,
            DueDate = dueDate,
            Priority = dueDate.HasValue && (dueDate.Value - DateTime.UtcNow).TotalDays <= 3
                ? Priority.High
                : Priority.Medium,
            Status = StudentTaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudentTasks.Add(task);
        await _context.SaveChangesAsync();
    }

    public async Task CreateFromEventAsync(Guid studentId, Guid eventId, string eventTitle, DateTime? dueDate)
    {
        var existingTask = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.StudentId == studentId
                && t.SourceType == TaskSourceType.Event
                && t.SourceId == eventId);

        if (existingTask != null)
            return;

        var task = new StudentTask
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Title = $"Register for: {eventTitle}",
            SourceType = TaskSourceType.Event,
            SourceId = eventId,
            DueDate = dueDate,
            Priority = Priority.Medium,
            Status = StudentTaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudentTasks.Add(task);
        await _context.SaveChangesAsync();
    }

    public async Task CreateFromAnnouncementAsync(Guid studentId, Guid announcementId, string announcementTitle)
    {
        var existingTask = await _context.StudentTasks
            .FirstOrDefaultAsync(t => t.StudentId == studentId
                && t.SourceType == TaskSourceType.Announcement
                && t.SourceId == announcementId);

        if (existingTask != null)
            return;

        var task = new StudentTask
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Title = $"Action Required: {announcementTitle}",
            SourceType = TaskSourceType.Announcement,
            SourceId = announcementId,
            Priority = Priority.High,
            Status = StudentTaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudentTasks.Add(task);
        await _context.SaveChangesAsync();
    }

    private TaskDto MapToDto(StudentTask task)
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
}
