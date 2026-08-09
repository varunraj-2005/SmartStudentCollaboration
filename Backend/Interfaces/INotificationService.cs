using VSBians.API.DTOs.Notification;

namespace VSBians.API.Interfaces;

public interface INotificationService
{
    Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(Guid userId, int pageSize = 20, int pageNumber = 1);
    Task<IEnumerable<NotificationDto>> GetUnreadNotificationsAsync(Guid userId);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<NotificationDto> MarkAsReadAsync(Guid notificationId, Guid userId);
    Task MarkAllAsReadAsync(Guid userId);
    Task DeleteNotificationAsync(Guid notificationId, Guid userId);
    Task<NotificationDto?> GetNotificationByIdAsync(Guid notificationId, Guid userId);
}
