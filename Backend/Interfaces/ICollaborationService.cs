using VSBians.API.DTOs.Collaboration;

namespace VSBians.API.Interfaces;

public interface ICollaborationService
{
    Task<CollaborationRequestDto> CreateAsync(Guid createdBy, CreateCollaborationRequest request);
    Task<CollaborationRequestDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<CollaborationRequestDto>> GetMyRequestsAsync(Guid studentId);
    Task<IEnumerable<CollaborationRequestDto>> GetOpenRequestsAsync();
    Task<CollaborationRequestDto> JoinAsync(Guid requestId, Guid studentId);
    Task<CollaborationRequestDto> UpdateAsync(Guid id, UpdateCollaborationRequest request);
    Task DeleteAsync(Guid id, Guid studentId);
    Task<IEnumerable<StudentMatchDto>> GetSkillMatchedStudentsAsync(List<string> requiredSkills, Guid excludeStudentId);
}
