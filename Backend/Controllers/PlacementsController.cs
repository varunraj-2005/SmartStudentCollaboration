using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Placement;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Placement opportunities endpoints.
/// Teachers and admins create and manage opportunities.
/// Students view and apply for placements relevant to them.
/// </summary>
[ApiController]
[Route("api/placements")]
[Tags("Placements")]
[Authorize]
[Produces("application/json")]
public class PlacementsController : ControllerBase
{
    private readonly IPlacementService _placements;
    private readonly ILogger<PlacementsController> _logger;

    public PlacementsController(IPlacementService placements, ILogger<PlacementsController> logger)
    {
        _placements = placements;
        _logger = logger;
    }

    /// <summary>
    /// Create a new placement opportunity.
    /// Admin and Teacher roles only.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<PlacementOpportunityDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    public async Task<IActionResult> CreatePlacement([FromBody] CreatePlacementRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<object>.Fail("Validation failed", 400, errors));
            }

            var userId = GetCurrentUserId();
            var placement = await _placements.CreateAsync(request, userId);

            _logger.LogInformation("Placement opportunity created by user {UserId}", userId);
            return StatusCode(201, ApiResponse<PlacementOpportunityDto>.Created(placement, "Placement opportunity created"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating placement opportunity");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to create placement opportunity"));
        }
    }

    /// <summary>
    /// Get all placement opportunities.
    /// Visible to all authenticated users.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlacementOpportunityDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetAllPlacements()
    {
        try
        {
            var placements = await _placements.GetAllAsync();
            return Ok(ApiResponse<IEnumerable<PlacementOpportunityDto>>.Ok(placements, "Placements retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving placements");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve placements"));
        }
    }

    /// <summary>
    /// Get placement opportunities relevant to the current student.
    /// Filters based on student's skills, year, and department tags.
    /// Students only.
    /// </summary>
    [HttpGet("my")]
    [Authorize(Policy = "StudentOnly")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlacementOpportunityDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetMyPlacements()
    {
        try
        {
            var userId = GetCurrentUserId();
            var placements = await _placements.GetForStudentAsync(userId);
            return Ok(ApiResponse<IEnumerable<PlacementOpportunityDto>>.Ok(placements, "Your placements retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving student placements");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve placements"));
        }
    }

    /// <summary>
    /// Search placement opportunities by company name, skills, or deadline.
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlacementOpportunityDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> SearchPlacements(
        [FromQuery] string? search = null,
        [FromQuery] string? skill = null,
        [FromQuery] DateTime? afterDeadline = null)
    {
        try
        {
            var placements = await _placements.GetFilteredAsync(search, skill, afterDeadline);
            return Ok(ApiResponse<IEnumerable<PlacementOpportunityDto>>.Ok(placements, "Search results retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching placements");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to search placements"));
        }
    }

    /// <summary>
    /// Get a specific placement opportunity by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PlacementOpportunityDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetPlacementById(Guid id)
    {
        try
        {
            var placement = await _placements.GetByIdAsync(id);

            if (placement == null)
                return NotFound(ApiResponse<object>.NotFound("Placement opportunity not found"));

            return Ok(ApiResponse<PlacementOpportunityDto>.Ok(placement));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving placement {PlacementId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve placement"));
        }
    }

    /// <summary>
    /// Update an existing placement opportunity.
    /// Admin and Teacher roles only.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<PlacementOpportunityDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> UpdatePlacement(Guid id, [FromBody] UpdatePlacementRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<object>.Fail("Validation failed", 400, errors));
            }

            var placement = await _placements.UpdateAsync(id, request);

            _logger.LogInformation("Placement {PlacementId} updated", id);
            return Ok(ApiResponse<PlacementOpportunityDto>.Ok(placement, "Placement updated successfully"));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Placement opportunity not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating placement {PlacementId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to update placement"));
        }
    }

    /// <summary>
    /// Delete a placement opportunity.
    /// Admin and Teacher roles only.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> DeletePlacement(Guid id)
    {
        try
        {
            await _placements.DeleteAsync(id);

            _logger.LogInformation("Placement {PlacementId} deleted", id);
            return Ok(ApiResponse.Ok("Placement opportunity deleted successfully"));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Placement opportunity not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting placement {PlacementId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to delete placement"));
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
