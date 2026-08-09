using VSBians.API.Enums;

namespace VSBians.API.Interfaces;

public interface ITargetingService
{
    Task<List<Guid>> GetMatchingStudentIdsAsync(IEnumerable<Guid> tagIds, MatchingMode mode);
    Task<int> CreateNotificationsForMatchingStudentsAsync(
        IEnumerable<Guid> tagIds,
        MatchingMode mode,
        Guid? announcementId,
        string title,
        string message,
        Priority priority);
}
