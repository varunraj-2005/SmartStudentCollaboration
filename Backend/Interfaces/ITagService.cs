using VSBians.API.DTOs.Tag;

namespace VSBians.API.Interfaces;

public interface ITagService
{
    // ─── Tag CRUD ─────────────────────────────────────────────────────────────
    Task<List<TagDto>> GetAllTagsAsync();
    Task<TagDto> GetTagByIdAsync(Guid id);
    Task<TagDto> CreateTagAsync(CreateTagRequest request, Guid createdByUserId);
    Task<TagDto> UpdateTagAsync(Guid id, UpdateTagRequest request);
    Task DeleteTagAsync(Guid id);

    // ─── Student-Tag assignment ───────────────────────────────────────────────
    Task<TagStudentsResponse> GetStudentsByTagAsync(Guid tagId);
    Task AssignTagToStudentAsync(Guid studentId, Guid tagId, Guid assignedByUserId, string? notes = null);
    Task RemoveTagFromStudentAsync(Guid studentId, Guid tagId, Guid removedByUserId, string? notes = null);

    // ─── Audit ───────────────────────────────────────────────────────────────
    Task<List<TagAuditDto>> GetTagAuditAsync(Guid? studentId, Guid? tagId, int limit = 100);
}
