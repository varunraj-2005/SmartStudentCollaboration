using VSBians.API.DTOs.Dashboard;

namespace VSBians.API.Interfaces;

public interface IDashboardService
{
    Task<StudentDashboardDto> GetStudentDashboardAsync(Guid studentId);
}
