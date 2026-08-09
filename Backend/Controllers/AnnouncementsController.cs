using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Announcement;
using VSBians.API.DTOs.Common;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/announcements")]
[Tags("Announcements")]
[Authorize]
public class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService _announcements;
    private readonly IStudentService _students;

    public AnnouncementsController(
        IAnnouncementService announcements,
        IStudentService students)
    {
        _announcements = announcements;
        _students      = students;
    }

    /// <summary>List all active announcements (Teacher/Admin see all; students see personal).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (GetRole() == "Student")
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            var result  = await _announcements.GetForStudentAsync(profile.Id, page, pageSize);
            return Ok(ApiResponse<PagedResponse<AnnouncementDto>>.Ok(result));
        }
        else
        {
            var result = await _announcements.GetAllAsync(page, pageSize);
            return Ok(ApiResponse<PagedResponse<AnnouncementDto>>.Ok(result));
        }
    }

    /// <summary>Get a single announcement by ID.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(ApiResponse<AnnouncementDto>.Ok(await _announcements.GetByIdAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>
    /// Create an announcement. Select target tags for personalized delivery.
    /// Returns the number of students reached.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateAnnouncementRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed", 400,
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        try
        {
            var result = await _announcements.CreateAsync(request, GetUserId());
            return StatusCode(201, ApiResponse<CreateAnnouncementResponse>.Created(
                result, $"Announcement published. {result.StudentsReached} students reached."));
        }
        catch (Exception ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>Update an announcement (creator or admin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAnnouncementRequest request)
    {
        try
        {
            var result = await _announcements.UpdateAsync(id, request, GetUserId());
            return Ok(ApiResponse<AnnouncementDto>.Ok(result, "Announcement updated"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Deactivate an announcement (admin only).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _announcements.DeleteAsync(id, GetUserId()); return Ok(ApiResponse.Ok("Announcement deactivated")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Delivery statistics: reached / read / unread (Teacher/Admin).</summary>
    [HttpGet("{id:guid}/stats")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetStats(Guid id)
    {
        try { return Ok(ApiResponse<AnnouncementStatsDto>.Ok(await _announcements.GetStatsAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    private Guid   GetUserId() { var c = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier); return Guid.TryParse(c, out var id) ? id : Guid.Empty; }
    private string GetRole()   => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "";
}
