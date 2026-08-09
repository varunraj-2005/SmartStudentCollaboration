using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Event;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/events")]
[Tags("Events")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly IEventService _events;
    private readonly IStudentService _students;

    public EventsController(IEventService events, IStudentService students)
    {
        _events   = events;
        _students = students;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        Guid? studentId = null;
        if (GetRole() == "Student")
        {
            var p = await _students.GetProfileByUserIdAsync(GetUserId());
            studentId = p.Id;
        }
        return Ok(ApiResponse<PagedResponse<EventDto>>.Ok(
            await _events.GetAllAsync(page, pageSize, studentId)));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var userId = GetRole() == "Student" ? (Guid?)GetUserId() : null;
            return Ok(ApiResponse<EventDto>.Ok(await _events.GetByIdAsync(id, userId)));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed", 400,
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        try
        {
            var ev = await _events.CreateAsync(request, GetUserId());
            return StatusCode(201, ApiResponse<EventDto>.Created(ev, "Event created"));
        }
        catch (ArgumentException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventRequest request)
    {
        try { return Ok(ApiResponse<EventDto>.Ok(await _events.UpdateAsync(id, request, GetUserId()))); }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _events.DeleteAsync(id); return Ok(ApiResponse.Ok("Event deactivated")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Register the authenticated student for an event.</summary>
    [HttpPost("{id:guid}/register")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> Register(Guid id)
    {
        try
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            var reg = await _events.RegisterStudentAsync(id, profile.Id);
            return StatusCode(201, ApiResponse<EventRegistrationDto>.Created(reg, "Registered successfully"));
        }
        catch (KeyNotFoundException ex)    { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)       { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>Cancel the authenticated student's registration.</summary>
    [HttpDelete("{id:guid}/register")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> CancelRegistration(Guid id)
    {
        try
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            await _events.CancelRegistrationAsync(id, profile.Id);
            return Ok(ApiResponse.Ok("Registration cancelled"));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>List all registrations for an event (Staff/Admin).</summary>
    [HttpGet("{id:guid}/registrations")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetRegistrations(Guid id)
    {
        try
        {
            var list = await _events.GetRegistrationsAsync(id);
            return Ok(ApiResponse<List<EventRegistrationDto>>.Ok(list));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    private Guid   GetUserId() { var c = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier); return Guid.TryParse(c, out var id) ? id : Guid.Empty; }
    private string GetRole()   => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "";
}
