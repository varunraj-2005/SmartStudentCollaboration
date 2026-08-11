using VSBians.API.DTOs.Teacher;

namespace VSBians.API.Interfaces;

public interface ITeacherService
{
    Task<TeacherProfileDto> GetProfileAsync(Guid teacherProfileId);
    Task<TeacherProfileDto> GetProfileByUserIdAsync(Guid userId);
    Task<TeacherProfileDto> UpdateProfileAsync(Guid teacherProfileId, UpdateTeacherProfileRequest request, Guid requestingUserId);
    Task<List<TeacherProfileDto>> GetAllTeachersAsync();
    Task<TeacherStatsDto> GetTeacherStatsAsync(Guid teacherUserId);
}
