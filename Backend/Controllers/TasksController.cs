using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Task;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// Personal student tasks: create, read, update, complete, and delete.
/// Tasks are auto-generated from assignments/events or created manually by students.
/// </summary>
[ApiController]
[Route("api/tasks")]
[Tags("Tasks")]
[Authorize(Policy = "StudentOnly")]
[Produces("application/json")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;
    private readonly IStudentService _students;
    private readonly ILogger<TasksController> _logger;

    public TasksController(ITaskService tasks, IStudentService students, ILogger<TasksController> logger)
    {
        _tasks = tasks;
        _students = students;
        _logger = logger;
    }

    /// <summary>
    /// Get all tasks for the current student.
    /// Optionally filter by status (Pending, Completed, Overdue).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<TaskDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetAllTasks([FromQuery] string? status = null)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var tasks = await _tasks.GetStudentTasksAsync(studentId, status);
            return Ok(ApiResponse<IEnumerable<TaskDto>>.Ok(tasks, "Tasks retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tasks");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve tasks"));
        }
    }

    /// <summary>
    /// Get a specific task by ID.
    /// Students can only view their own tasks.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> GetTaskById(Guid id)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var task = await _tasks.GetByIdAsync(id, studentId);

            if (task == null)
                return NotFound(ApiResponse<object>.NotFound("Task not found"));

            return Ok(ApiResponse<TaskDto>.Ok(task));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving task {TaskId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve task"));
        }
    }

    /// <summary>
    /// Create a new personal task.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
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
            var task = await _tasks.CreateAsync(studentId, request);

            _logger.LogInformation("Task created successfully for student {StudentId}", studentId);
            return StatusCode(201, ApiResponse<TaskDto>.Created(task, "Task created successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating task");
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to create task"));
        }
    }

    /// <summary>
    /// Update an existing task.
    /// Students can only update their own tasks.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> UpdateTask(Guid id, [FromBody] UpdateTaskRequest request)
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
            var task = await _tasks.UpdateAsync(id, studentId, request);

            _logger.LogInformation("Task {TaskId} updated for student {StudentId}", id, studentId);
            return Ok(ApiResponse<TaskDto>.Ok(task, "Task updated successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Task not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating task {TaskId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to update task"));
        }
    }

    /// <summary>
    /// Mark a task as completed.
    /// </summary>
    [HttpPut("{id:guid}/complete")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> CompleteTask(Guid id)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var task = await _tasks.CompleteAsync(id, studentId);

            _logger.LogInformation("Task {TaskId} marked as completed for student {StudentId}", id, studentId);
            return Ok(ApiResponse<TaskDto>.Ok(task, "Task marked as completed"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Task not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing task {TaskId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to complete task"));
        }
    }

    /// <summary>
    /// Delete a task.
    /// Students can only delete their own tasks.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 403)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> DeleteTask(Guid id)
    {
        try
        {
            var studentId = GetCurrentStudentId();
            await _tasks.DeleteAsync(id, studentId);

            _logger.LogInformation("Task {TaskId} deleted for student {StudentId}", id, studentId);
            return Ok(ApiResponse.Ok("Task deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.NotFound("Task not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting task {TaskId}", id);
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to delete task"));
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
