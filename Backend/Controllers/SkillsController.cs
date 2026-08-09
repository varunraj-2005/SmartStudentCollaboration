using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Student;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/skills")]
[Tags("Skills")]
[Authorize]
public class SkillsController : ControllerBase
{
    private readonly ISkillService _skills;
    public SkillsController(ISkillService skills) => _skills = skills;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var list = await _skills.GetAllAsync();
        return Ok(ApiResponse<List<SkillDto>>.Ok(list));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(ApiResponse<SkillDto>.Ok(await _skills.GetByIdAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    [HttpPost]
    [Authorize(Policy = "StaffOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateSkillRequest request)
    {
        try
        {
            var skill = await _skills.CreateAsync(request);
            return StatusCode(201, ApiResponse<SkillDto>.Created(skill));
        }
        catch (ArgumentException ex) { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
    }
}
