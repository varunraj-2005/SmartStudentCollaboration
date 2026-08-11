using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Teacher;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/teachers")]
[Tags("Teachers")]
[Authorize]
public class TeachersController : ControllerBase
{
    private readonly ITeacherService _teachers;
    public TeachersController(ITeacherService teachers) => _teachers = teachers;

    [HttpGet]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetAll()
    {
        var list = await _teachers.GetAllTeachersAsync();
        return Ok(ApiResponse<List<TeacherProfileDto>>.Ok(list));
    }

    [HttpGet("me")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> GetMyProfile()
    {
        try
        {
            var profile = await _teachers.GetProfileByUserIdAsync(GetUserId());
            return Ok(ApiResponse<TeacherProfileDto>.Ok(profile));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    [HttpGet("stats")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _teachers.GetTeacherStatsAsync(GetUserId());
        return Ok(ApiResponse<TeacherStatsDto>.Ok(stats));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(ApiResponse<TeacherProfileDto>.Ok(await _teachers.GetProfileAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTeacherProfileRequest request)
    {
        try
        {
            var result = await _teachers.UpdateProfileAsync(id, request, GetUserId());
            return Ok(ApiResponse<TeacherProfileDto>.Ok(result, "Profile updated"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}
