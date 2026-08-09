using VSBians.API.DTOs.Placement;

namespace VSBians.API.Interfaces;

public interface IPlacementService
{
    Task<PlacementOpportunityDto> CreateAsync(CreatePlacementRequest request, Guid createdBy);
    Task<PlacementOpportunityDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<PlacementOpportunityDto>> GetAllAsync();
    Task<IEnumerable<PlacementOpportunityDto>> GetForStudentAsync(Guid studentId);
    Task<IEnumerable<PlacementOpportunityDto>> GetFilteredAsync(string? search, string? skill, DateTime? afterDeadline);
    Task<PlacementOpportunityDto> UpdateAsync(Guid id, UpdatePlacementRequest request);
    Task DeleteAsync(Guid id);
}
