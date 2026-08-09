using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Student;
using VSBians.API.DTOs.Tag;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/students")]
[Tags("Students")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _students;
    private readonly ITagService _tags;

    public StudentsController(IStudentService students, ITagService tags)
    {
        _students = students;
        _tags     = tags;
    }

    /// <summary>List all students (Admin/Teacher only) with optional filters.</summary>
    [HttpGet]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] Guid? departmentId = null,
        [FromQuery] int? year = null)
    {
        var result = await _students.GetAllStudentsAsync(page, pageSize, search, departmentId, year);
        return Ok(ApiResponse<PagedResponse<StudentSummaryDto>>.Ok(result));
    }

    /// <summary>Get a student profile by their StudentProfile ID.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var profile = await _students.GetProfileAsync(id);
            // Students can only view their own profile unless Admin/Teacher
            var userId = GetUserId();
            if (GetRole() == "Student" && profile.UserId != userId)
                return Forbid();
            return Ok(ApiResponse<StudentProfileDto>.Ok(profile));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Get the current student's own profile (convenience endpoint).</summary>
    [HttpGet("me")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> GetMyProfile()
    {
        try
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            return Ok(ApiResponse<StudentProfileDto>.Ok(profile));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Update student profile fields (student updates own; admin updates any).</summary>
    [HttpPut("{id:guid}/profile")]
    public async Task<IActionResult> UpdateProfile(Guid id, [FromBody] UpdateStudentProfileRequest request)
    {
        try
        {
            var result = await _students.UpdateProfileAsync(id, request, GetUserId());
            return Ok(ApiResponse<StudentProfileDto>.Ok(result, "Profile updated"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Get a student's skills.</summary>
    [HttpGet("{id:guid}/skills")]
    public async Task<IActionResult> GetSkills(Guid id)
    {
        var skills = await _students.GetSkillsAsync(id);
        return Ok(ApiResponse<List<StudentSkillDto>>.Ok(skills));
    }

    /// <summary>Add a skill to the student's profile.</summary>
    [HttpPost("{id:guid}/skills")]
    public async Task<IActionResult> AddSkill(Guid id, [FromBody] AddSkillRequest request)
    {
        try
        {
            var skill = await _students.AddSkillAsync(id, request, GetUserId());
            return StatusCode(201, ApiResponse<StudentSkillDto>.Created(skill));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)        { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Remove a skill from the student's profile.</summary>
    [HttpDelete("{id:guid}/skills/{skillId:guid}")]
    public async Task<IActionResult> RemoveSkill(Guid id, Guid skillId)
    {
        try
        {
            await _students.RemoveSkillAsync(id, skillId, GetUserId());
            return Ok(ApiResponse.Ok("Skill removed"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Get or create the student's career profile.</summary>
    [HttpGet("{id:guid}/career")]
    public async Task<IActionResult> GetCareer(Guid id)
    {
        var cp = await _students.GetCareerProfileAsync(id);
        return Ok(ApiResponse<CareerProfileDto?>.Ok(cp));
    }

    /// <summary>Create or update the student's career profile.</summary>
    [HttpPut("{id:guid}/career")]
    public async Task<IActionResult> UpsertCareer(Guid id, [FromBody] UpsertCareerProfileRequest request)
    {
        try
        {
            var cp = await _students.UpsertCareerProfileAsync(id, request, GetUserId());
            return Ok(ApiResponse<CareerProfileDto>.Ok(cp, "Career profile saved"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }

    private string GetRole() => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "";

    // ─── Student Tags (canonical /api/students/{id}/tags route) ───────────────

    /// <summary>Get all tags assigned to a student.</summary>
    [HttpGet("{id:guid}/tags")]
    public async Task<IActionResult> GetTags(Guid id)
    {
        // Students can only view their own tags
        if (GetRole() == "Student")
        {
            var profile = await _students.GetProfileAsync(id);
            if (profile.UserId != GetUserId()) return Forbid();
        }
        var result = await _tags.GetStudentsByTagAsync(Guid.Empty);
        // Return just this student's tags via profile
        var p = await _students.GetProfileAsync(id);
        return Ok(ApiResponse<List<StudentTagDto>>.Ok(p.Tags));
    }

    /// <summary>Assign a tag to a student (Admin/Teacher only).</summary>
    [HttpPost("{id:guid}/tags/{tagId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> AssignTag(Guid id, Guid tagId, [FromBody] AssignTagRequest? request)
    {
        try
        {
            await _tags.AssignTagToStudentAsync(id, tagId, GetUserId(), request?.Notes);
            return StatusCode(201, ApiResponse.Created("Tag assigned"));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)    { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
    }

    /// <summary>Remove a tag from a student (Admin/Teacher only).</summary>
    [HttpDelete("{id:guid}/tags/{tagId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> RemoveTag(Guid id, Guid tagId)
    {
        try
        {
            await _tags.RemoveTagFromStudentAsync(id, tagId, GetUserId());
            return Ok(ApiResponse.Ok("Tag removed"));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }
}
