using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Notification;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Notification endpoints: retrieve, mark as read, and delete notifications.
/// All operations are user-scoped (users can only access their own notifications).
/// </summary>
[ApiController]
[Route("api/notifications")]
[Tags("Notifications")]
[Authorize]
[Produces("application/json")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(INotificationService notifications, ILogger<NotificationsController> logger)
    {
        _notifications = notifications;
        _logger = logger;
    }

    /// <summary>
    /// Get all notifications for the current user with pagination.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<NotificationDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetAllNotifications(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notifications = await _notifications.GetUserNotificationsAsync(userId, pageSize, pageNumber);

            var total = notifications.Count();
            var paged = PagedResponse<NotificationDto>.Create(
                notifications,
                total,
                pageNumber,
                pageSize);

            return Ok(ApiResponse<PagedResponse<NotificationDto>>.Ok(paged, "Notifications retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving notifications");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve notifications"));
        }
    }

    /// <summary>
    /// Get all unread notifications for the current user.
    /// </summary>
    [HttpGet("unread")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<NotificationDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetUnreadNotifications()
    {
        try
        {
            var userId = GetCurrentUserId();
            var notifications = await _notifications.GetUnreadNotificationsAsync(userId);
            return Ok(ApiResponse<IEnumerable<NotificationDto>>.Ok(notifications, "Unread notifications retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving unread notifications");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve unread notifications"));
        }
    }

    /// <summary>
    /// Get the count of unread notifications for the current user.
    /// </summary>
    [HttpGet("unread/count")]
    [ProducesResponseType(typeof(ApiResponse<UnreadCountDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetUnreadCount()
    {
        try
        {
            var userId = GetCurrentUserId();
            var count = await _notifications.GetUnreadCountAsync(userId);
            return Ok(ApiResponse<UnreadCountDto>.Ok(new UnreadCountDto { UnreadCount = count }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving unread count");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve unread count"));
        }
    }

    /// <summary>
    /// Get a specific notification by ID.
    /// Users can only view their own notifications.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetNotificationById(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notification = await _notifications.GetNotificationByIdAsync(id, userId);

            if (notification == null)
                return NotFound(ApiResponse<object>.NotFound("Notification not found"));

            return Ok(ApiResponse<NotificationDto>.Ok(notification));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving notification {NotificationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve notification"));
        }
    }

    /// <summary>
    /// Mark a specific notification as read.
    /// Users can only mark their own notifications.
    /// </summary>
    [HttpPut("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notification = await _notifications.MarkAsReadAsync(id, userId);

            _logger.LogInformation("Notification {NotificationId} marked as read for user {UserId}", id, userId);
            return Ok(ApiResponse<NotificationDto>.Ok(notification, "Notification marked as read"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Notification not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification {NotificationId} as read", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to mark notification as read"));
        }
    }

    /// <summary>
    /// Mark all notifications as read for the current user.
    /// </summary>
    [HttpPut("read-all")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        try
        {
            var userId = GetCurrentUserId();
            await _notifications.MarkAllAsReadAsync(userId);

            _logger.LogInformation("All notifications marked as read for user {UserId}", userId);
            return Ok(ApiResponse.Ok("All notifications marked as read"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking all notifications as read");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to mark all notifications as read"));
        }
    }

    /// <summary>
    /// Delete a notification.
    /// Users can only delete their own notifications.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> DeleteNotification(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _notifications.DeleteNotificationAsync(id, userId);

            _logger.LogInformation("Notification {NotificationId} deleted for user {UserId}", id, userId);
            return Ok(ApiResponse.Ok("Notification deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Notification not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting notification {NotificationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to delete notification"));
        }
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Extracts the current user ID from JWT claims.</summary>
    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirstValue("userId")
                 ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(claim, out var id))
            throw new UnauthorizedAccessException("Invalid user ID in token");

        return id;
    }
}
