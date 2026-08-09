using VSBians.API.DTOs.Task;
using VSBians.API.Entities;

namespace VSBians.API.Interfaces;

public interface ITaskService
{
    Task<TaskDto> CreateAsync(Guid studentId, CreateTaskRequest request);
    Task<TaskDto?> GetByIdAsync(Guid taskId, Guid studentId);
    Task<IEnumerable<TaskDto>> GetStudentTasksAsync(Guid studentId, string? status = null);
    Task<IEnumerable<TaskDto>> GetOverdueTasksAsync(Guid studentId);
    Task<IEnumerable<TaskDto>> GetUpcomingTasksAsync(Guid studentId, int daysAhead = 7);
    Task<TaskDto> UpdateAsync(Guid taskId, Guid studentId, UpdateTaskRequest request);
    Task<TaskDto> CompleteAsync(Guid taskId, Guid studentId);
    Task DeleteAsync(Guid taskId, Guid studentId);
    Task CreateFromAssignmentAsync(Guid studentId, Guid assignmentId, string assignmentTitle, DateTime? dueDate);
    Task CreateFromEventAsync(Guid studentId, Guid eventId, string eventTitle, DateTime? dueDate);
    Task CreateFromAnnouncementAsync(Guid studentId, Guid announcementId, string announcementTitle);
}
