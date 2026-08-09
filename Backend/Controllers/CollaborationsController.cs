using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Collaboration;
using VSBians.API.DTOs.Common;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Project collaboration endpoints.
/// Students can create collaboration requests, join others' requests, and view matches.
/// </summary>
[ApiController]
[Route("api/collaborations")]
[Tags("Collaborations")]
[Authorize(Policy = "StudentOnly")]
[Produces("application/json")]
public class CollaborationsController : ControllerBase
{
    private readonly ICollaborationService _collaborations;
    private readonly ILogger<CollaborationsController> _logger;

    public CollaborationsController(ICollaborationService collaborations, ILogger<CollaborationsController> logger)
    {
        _collaborations = collaborations;
        _logger = logger;
    }

    /// <summary>
    /// Create a new collaboration request.
    /// The authenticated student becomes the creator.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CollaborationRequestDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> CreateCollaboration([FromBody] CreateCollaborationRequest request)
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

            var studentId = GetCurrentStudentId();
            var collaboration = await _collaborations.CreateAsync(studentId, request);

            _logger.LogInformation("Collaboration request created by student {StudentId}", studentId);
            return StatusCode(201, ApiResponse<CollaborationRequestDto>.Created(collaboration, "Collaboration request created"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating collaboration request");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to create collaboration request"));
        }
    }

    /// <summary>
    /// Get all open collaboration requests (not full).
    /// </summary>
    [HttpGet("open")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<CollaborationRequestDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetOpenCollaborations()
    {
        try
        {
            var collaborations = await _collaborations.GetOpenRequestsAsync();
            return Ok(ApiResponse<IEnumerable<CollaborationRequestDto>>.Ok(collaborations, "Open collaborations retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving open collaborations");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve open collaborations"));
        }
    }

    /// <summary>
    /// Get all collaboration requests created by or involving the current student.
    /// </summary>
    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<CollaborationRequestDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetMyCollaborations()
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var collaborations = await _collaborations.GetMyRequestsAsync(studentId);
            return Ok(ApiResponse<IEnumerable<CollaborationRequestDto>>.Ok(collaborations, "My collaborations retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving my collaborations");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve collaborations"));
        }
    }

    /// <summary>
    /// Get a specific collaboration request by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CollaborationRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetCollaborationById(Guid id)
    {
        try
        {
            var collaboration = await _collaborations.GetByIdAsync(id);

            if (collaboration == null)
                return NotFound(ApiResponse<object>.NotFound("Collaboration request not found"));

            return Ok(ApiResponse<CollaborationRequestDto>.Ok(collaboration));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving collaboration {CollaborationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve collaboration"));
        }
    }

    /// <summary>
    /// Join an existing collaboration request.
    /// The current student will be added as a member if there is space.
    /// </summary>
    [HttpPost("{id:guid}/join")]
    [ProducesResponseType(typeof(ApiResponse<CollaborationRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    public async Task<IActionResult> JoinCollaboration(Guid id)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var collaboration = await _collaborations.JoinAsync(id, studentId);

            _logger.LogInformation("Student {StudentId} joined collaboration {CollaborationId}", studentId, id);
            return Ok(ApiResponse<CollaborationRequestDto>.Ok(collaboration, "Successfully joined collaboration"));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Collaboration request not found"));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<object>.Conflict(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining collaboration {CollaborationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to join collaboration"));
        }
    }

    /// <summary>
    /// Update a collaboration request.
    /// Only the creator can update the request.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CollaborationRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> UpdateCollaboration(Guid id, [FromBody] UpdateCollaborationRequest request)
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

            var collaboration = await _collaborations.UpdateAsync(id, request);

            _logger.LogInformation("Collaboration {CollaborationId} updated", id);
            return Ok(ApiResponse<CollaborationRequestDto>.Ok(collaboration, "Collaboration updated successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Collaboration request not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating collaboration {CollaborationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to update collaboration"));
        }
    }

    /// <summary>
    /// Delete a collaboration request.
    /// Only the creator can delete the request.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> DeleteCollaboration(Guid id)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            await _collaborations.DeleteAsync(id, studentId);

            _logger.LogInformation("Collaboration {CollaborationId} deleted by student {StudentId}", id, studentId);
            return Ok(ApiResponse.Ok("Collaboration request deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Collaboration request not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting collaboration {CollaborationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to delete collaboration"));
        }
    }

    /// <summary>
    /// Get students with matching skills for a collaboration request.
    /// Helps identify potential collaborators based on required skills.
    /// </summary>
    [HttpGet("{id:guid}/skill-matches")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<StudentMatchDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetSkillMatches(Guid id)
    {
        try
        {
            var collaboration = await _collaborations.GetByIdAsync(id);

            if (collaboration == null)
                return NotFound(ApiResponse<object>.NotFound("Collaboration request not found"));

            var studentId = GetCurrentStudentId();

            // Parse required skills from the collaboration request
            var requiredSkills = collaboration.RequiredSkills?
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList() ?? new List<string>();

            if (requiredSkills.Count == 0)
                return Ok(ApiResponse<IEnumerable<StudentMatchDto>>.Ok(Enumerable.Empty<StudentMatchDto>(), "No required skills specified"));

            var matches = await _collaborations.GetSkillMatchedStudentsAsync(requiredSkills, studentId);

            _logger.LogInformation("Skill matches retrieved for collaboration {CollaborationId}", id);
            return Ok(ApiResponse<IEnumerable<StudentMatchDto>>.Ok(matches, "Matching students retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving skill matches for collaboration {CollaborationId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve skill matches"));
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
