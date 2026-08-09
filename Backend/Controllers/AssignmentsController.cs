using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Assignment;
using VSBians.API.DTOs.Common;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/assignments")]
[Tags("Assignments")]
[Authorize]
public class AssignmentsController : ControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly IStudentService _students;

    public AssignmentsController(IAssignmentService assignments, IStudentService students)
    {
        _assignments = assignments;
        _students    = students;
    }

    /// <summary>List assignments — students see only relevant ones; staff see all.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool pendingOnly = false)
    {
        if (GetRole() == "Student")
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            var result  = await _assignments.GetForStudentAsync(profile.Id, page, pageSize, pendingOnly);
            return Ok(ApiResponse<PagedResponse<AssignmentDto>>.Ok(result));
        }
        return Ok(ApiResponse<PagedResponse<AssignmentDto>>.Ok(await _assignments.GetAllAsync(page, pageSize)));
    }

    /// <summary>Get a single assignment. Students see their own submission status.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            Guid? studentId = null;
            if (GetRole() == "Student")
            {
                var p = await _students.GetProfileByUserIdAsync(GetUserId());
                studentId = p.Id;
            }
            return Ok(ApiResponse<AssignmentDto>.Ok(await _assignments.GetByIdAsync(id, studentId)));
        }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Create an assignment (Teacher/Admin).</summary>
    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateAssignmentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed", 400,
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        try
        {
            var result = await _assignments.CreateAsync(request, GetUserId());
            return StatusCode(201, ApiResponse<AssignmentDto>.Created(result));
        }
        catch (ArgumentException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>Update assignment details (creator or admin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAssignmentRequest request)
    {
        try { return Ok(ApiResponse<AssignmentDto>.Ok(await _assignments.UpdateAsync(id, request, GetUserId()))); }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    /// <summary>Deactivate an assignment (admin).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _assignments.DeleteAsync(id); return Ok(ApiResponse.Ok("Assignment deactivated")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    // ─── Submission endpoints ─────────────────────────────────────────────────

    /// <summary>Submit a Google Drive URL for an assignment (Student).</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> Submit(Guid id, [FromBody] SubmitAssignmentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed", 400,
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        try
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            var result  = await _assignments.SubmitAsync(id, profile.Id, request);
            return StatusCode(201, ApiResponse<SubmissionDto>.Created(result,
                result.Status == "Late" ? "Submitted (late)." : "Submitted successfully."));
        }
        catch (KeyNotFoundException ex)      { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)         { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>Resubmit with a new Google Drive URL (Student, if allowed).</summary>
    [HttpPut("{id:guid}/resubmit")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> Resubmit(Guid id, [FromBody] SubmitAssignmentRequest request)
    {
        try
        {
            var profile = await _students.GetProfileByUserIdAsync(GetUserId());
            var result  = await _assignments.ResubmitAsync(id, profile.Id, request);
            return Ok(ApiResponse<SubmissionDto>.Ok(result, "Resubmitted successfully"));
        }
        catch (KeyNotFoundException ex)      { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)         { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>View all submissions for an assignment (Teacher/Admin).</summary>
    [HttpGet("{id:guid}/submissions")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetSubmissions(Guid id)
    {
        try { return Ok(ApiResponse<List<SubmissionDto>>.Ok(await _assignments.GetSubmissionsForAssignmentAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>Get a specific student's submission for an assignment (Teacher/Admin).</summary>
    [HttpGet("{id:guid}/submissions/{studentId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetStudentSubmission(Guid id, Guid studentId)
    {
        var sub = await _assignments.GetStudentSubmissionAsync(id, studentId);
        return sub is null
            ? NotFound(ApiResponse<object>.NotFound("No submission found."))
            : Ok(ApiResponse<SubmissionDto>.Ok(sub));
    }

    /// <summary>Grade a submission (Teacher/Admin).</summary>
    [HttpPut("submissions/{submissionId:guid}/grade")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Grade(Guid submissionId, [FromBody] GradeSubmissionRequest request)
    {
        try { return Ok(ApiResponse<SubmissionDto>.Ok(await _assignments.GradeAsync(submissionId, request, GetUserId()), "Graded")); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (ArgumentException ex)    { return BadRequest(ApiResponse<object>.Fail(ex.Message)); }
    }

    /// <summary>Get a submission by ID (Teacher/Admin).</summary>
    [HttpGet("submissions/{submissionId:guid}")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> GetSubmission(Guid submissionId)
    {
        try { return Ok(ApiResponse<SubmissionDto>.Ok(await _assignments.GetSubmissionByIdAsync(submissionId))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    /// <summary>
    /// Get the Google Drive URL to open a submission directly (Teacher/Admin).
    /// Authenticates the requester but does NOT bypass Google Drive permissions.
    /// </summary>
    [HttpGet("submissions/{submissionId:guid}/open")]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> OpenSubmission(Guid submissionId)
    {
        try
        {
            var url = await _assignments.GetSubmissionOpenUrlAsync(submissionId, GetUserId());
            return Ok(ApiResponse<object>.Ok(new { url }, "Redirect to this URL to open the submission in Google Drive"));
        }
        catch (KeyNotFoundException ex)     { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private Guid   GetUserId() { var c = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier); return Guid.TryParse(c, out var id) ? id : Guid.Empty; }
    private string GetRole()   => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "";
}
