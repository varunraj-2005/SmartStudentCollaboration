using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Student;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/departments")]
[Tags("Departments")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _depts;
    public DepartmentsController(IDepartmentService depts) => _depts = depts;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var list = await _depts.GetAllAsync();
        return Ok(ApiResponse<List<DepartmentDto>>.Ok(list));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(ApiResponse<DepartmentDto>.Ok(await _depts.GetByIdAsync(id))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateDepartmentRequest request)
    {
        try
        {
            var dept = await _depts.CreateAsync(request.Name, request.Code);
            return StatusCode(201, ApiResponse<DepartmentDto>.Created(dept));
        }
        catch (ArgumentException ex) { return Conflict(ApiResponse<object>.Conflict(ex.Message)); }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDepartmentRequest request)
    {
        try { return Ok(ApiResponse<DepartmentDto>.Ok(await _depts.UpdateAsync(id, request.Name, request.Code, request.IsActive))); }
        catch (KeyNotFoundException ex) { return NotFound(ApiResponse<object>.NotFound(ex.Message)); }
    }
}

public class CreateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class UpdateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
