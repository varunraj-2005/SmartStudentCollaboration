using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Dashboard;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Dashboard endpoint for students.
/// Aggregates profile, tasks, assignments, events, notifications, and placements
/// into a single comprehensive view for quick insights.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Tags("Dashboard")]
[Authorize(Policy = "StudentOnly")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IDashboardService dashboard, ILogger<DashboardController> logger)
    {
        _dashboard = dashboard;
        _logger = logger;
    }

    /// <summary>
    /// Get the complete student dashboard.
    /// Returns an aggregated view including:
    /// - Student profile summary
    /// - Today's tasks and overdue tasks
    /// - Upcoming assignments and events
    /// - Recent notifications
    /// - Important announcements
    /// - Relevant placement opportunities
    /// - Daily AI recommendation
    /// - Unread notification count
    /// - Last update timestamp
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<StudentDashboardDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetDashboard()
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var dashboard = await _dashboard.GetStudentDashboardAsync(studentId);

            _logger.LogInformation("Dashboard retrieved for student {StudentId}", studentId);
            return Ok(ApiResponse<StudentDashboardDto>.Ok(dashboard, "Dashboard retrieved successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Student profile not found for ID {StudentId}", GetCurrentStudentId());
            return NotFound(ApiResponse<object>.NotFound(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving dashboard for student {StudentId}", GetCurrentStudentId());
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve dashboard"));
        }
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Extracts the current student ID from JWT claims.</summary>
    private Guid GetCurrentStudentId()
    {
        var claim = User.FindFirstValue("userId")
                 ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(claim, out var id))
            throw new UnauthorizedAccessException("Invalid user ID in token");

        return id;
    }
}
