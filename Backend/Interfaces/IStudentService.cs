using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Student;

namespace VSBians.API.Interfaces;

public interface IStudentService
{
    Task<StudentProfileDto> GetProfileAsync(Guid studentId);
    Task<StudentProfileDto> GetProfileByUserIdAsync(Guid userId);
    Task<PagedResponse<StudentSummaryDto>> GetAllStudentsAsync(int page, int pageSize, string? search, Guid? departmentId, int? year);
    Task<StudentProfileDto> UpdateProfileAsync(Guid studentId, UpdateStudentProfileRequest request, Guid requestingUserId);

    // Skills
    Task<List<StudentSkillDto>> GetSkillsAsync(Guid studentId);
    Task<StudentSkillDto> AddSkillAsync(Guid studentId, AddSkillRequest request, Guid requestingUserId);
    Task UpdateSkillAsync(Guid studentId, Guid skillId, UpdateSkillRequest request, Guid requestingUserId);
    Task RemoveSkillAsync(Guid studentId, Guid skillId, Guid requestingUserId);

    // Career profile
    Task<CareerProfileDto> UpsertCareerProfileAsync(Guid studentId, UpsertCareerProfileRequest request, Guid requestingUserId);
    Task<CareerProfileDto?> GetCareerProfileAsync(Guid studentId);
}
