using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Tag;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Tag management: CRUD, student-tag assignment, and audit trail.
/// Only Admin/Teacher can assign or remove tags.
/// Students can view their own tags (via StudentsController).
/// </summary>
[ApiController]
[Route("api/tags")]
[Tags("Tags")]
[Authorize]
public class TagsController : ControllerBase
{
    private readonly ITagService _tags;
    public TagsController(ITagService tags) => _tags = tags;

    // ─── Tag CRUD ─────────────────────────────────────────────────────────────

    /// <summary>List all tags.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _tags.GetAllTagsAsync();
        return Ok(ApiResponse<List<TagDto>>.Ok(list));
    }

    /// <summary>Get a single tag by ID.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(ApiResponse<TagDto>.Ok(await _tags.GetTagByIdAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Create a new tag (Admin/Teacher only). Name must be UPPER_SNAKE_CASE.</summary>
    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateTagRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed", 400,
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        try
        {
            var tag = await _tags.CreateTagAsync(request, GetUserId());
            return StatusCode(201, ApiResponse<TagDto>.Created(tag));
        }
        catch (ArgumentException ex) { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
    }

    /// <summary>Update tag description or active status (Admin only).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTagRequest request)
    {
        try { return Ok(ApiResponse<TagDto>.Ok(await _tags.UpdateTagAsync(id, request), "Tag updated")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Deactivate a tag (soft-delete). Admin only.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _tags.DeleteTagAsync(id); return Ok(ApiResponse.Ok("Tag deactivated")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    // ─── Student-Tag assignment ───────────────────────────────────────────────

    /// <summary>List all students who have a specific tag.</summary>
    [HttpGet("{tagId:guid}/students")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetStudentsByTag(Guid tagId)
    {
        try { return Ok(ApiResponse<TagStudentsResponse>.Ok(await _tags.GetStudentsByTagAsync(tagId))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Assign a tag to a student (Admin/Teacher only).</summary>
    [HttpPost("students/{studentId:guid}/tags/{tagId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> AssignTag(
        Guid studentId, Guid tagId, [FromBody] AssignTagRequest? request)
    {
        try
        {
            await _tags.AssignTagToStudentAsync(studentId, tagId, GetUserId(), request?.Notes);
            return StatusCode(201, ApiResponse.Created("Tag assigned successfully"));
        }
        catch (KeyNotFoundException ex)  { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)     { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
    }

    /// <summary>Remove a tag from a student (Admin/Teacher only).</summary>
    [HttpDelete("students/{studentId:guid}/tags/{tagId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> RemoveTag(Guid studentId, Guid tagId)
    {
        try
        {
            await _tags.RemoveTagFromStudentAsync(studentId, tagId, GetUserId());
            return Ok(ApiResponse.Ok("Tag removed"));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    // ─── Audit ────────────────────────────────────────────────────────────────

    /// <summary>View tag assignment/removal audit trail. Filter by studentId or tagId.</summary>
    [HttpGet("audit")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetAudit(
        [FromQuery] Guid? studentId, [FromQuery] Guid? tagId, [FromQuery] int limit = 100)
    {
        var audit = await _tags.GetTagAuditAsync(studentId, tagId, Math.Min(limit, 500));
        return Ok(ApiResponse<List<TagAuditDto>>.Ok(audit));
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}
