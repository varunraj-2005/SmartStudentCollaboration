using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Event;

namespace VSBians.API.Interfaces;

public interface IEventService
{
    Task<EventDto> CreateAsync(CreateEventRequest request, Guid createdByUserId);
    Task<EventDto> GetByIdAsync(Guid id, Guid? studentUserId = null);
    Task<PagedResponse<EventDto>> GetAllAsync(int page, int pageSize, Guid? studentId = null);
    Task<EventDto> UpdateAsync(Guid id, UpdateEventRequest request, Guid requestingUserId);
    Task DeleteAsync(Guid id);

    // Registration
    Task<EventRegistrationDto> RegisterStudentAsync(Guid eventId, Guid studentId);
    Task CancelRegistrationAsync(Guid eventId, Guid studentId);
    Task<List<EventRegistrationDto>> GetRegistrationsAsync(Guid eventId);
}
