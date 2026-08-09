using VSBians.API.DTOs.Assignment;
using VSBians.API.DTOs.Common;

namespace VSBians.API.Interfaces;

public interface IAssignmentService
{
    // Assignment CRUD
    Task<AssignmentDto> CreateAsync(CreateAssignmentRequest request, Guid createdByUserId);
    Task<AssignmentDto> GetByIdAsync(Guid id, Guid? studentId = null);
    Task<PagedResponse<AssignmentDto>> GetAllAsync(int page, int pageSize);
    Task<PagedResponse<AssignmentDto>> GetForStudentAsync(Guid studentId, int page, int pageSize, bool pendingOnly = false);
    Task<AssignmentDto> UpdateAsync(Guid id, UpdateAssignmentRequest request, Guid requestingUserId);
    Task DeleteAsync(Guid id);

    // Submissions
    Task<SubmissionDto> SubmitAsync(Guid assignmentId, Guid studentId, SubmitAssignmentRequest request);
    Task<SubmissionDto> ResubmitAsync(Guid assignmentId, Guid studentId, SubmitAssignmentRequest request);
    Task<SubmissionDto> GradeAsync(Guid submissionId, GradeSubmissionRequest request, Guid gradedByUserId);
    Task<List<SubmissionDto>> GetSubmissionsForAssignmentAsync(Guid assignmentId);
    Task<SubmissionDto?> GetStudentSubmissionAsync(Guid assignmentId, Guid studentId);
    Task<SubmissionDto> GetSubmissionByIdAsync(Guid submissionId);
    Task<string> GetSubmissionOpenUrlAsync(Guid submissionId, Guid requestingUserId);
}
