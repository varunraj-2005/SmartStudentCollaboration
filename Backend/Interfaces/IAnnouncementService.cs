using VSBians.API.DTOs.Announcement;
using VSBians.API.DTOs.Common;

namespace VSBians.API.Interfaces;

public interface IAnnouncementService
{
    Task<CreateAnnouncementResponse> CreateAsync(CreateAnnouncementRequest request, Guid createdByUserId);
    Task<AnnouncementDto> GetByIdAsync(Guid id);
    Task<PagedResponse<AnnouncementDto>> GetAllAsync(int page, int pageSize, bool activeOnly = true);
    Task<PagedResponse<AnnouncementDto>> GetForStudentAsync(Guid studentId, int page, int pageSize);
    Task<AnnouncementDto> UpdateAsync(Guid id, UpdateAnnouncementRequest request, Guid requestingUserId);
    Task DeleteAsync(Guid id, Guid requestingUserId);
    Task<AnnouncementStatsDto> GetStatsAsync(Guid id);
}
