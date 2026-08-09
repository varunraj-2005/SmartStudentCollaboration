using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Tag;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
[Tags("Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<List<object>>), 200)]
    public async Task<IActionResult> GetAllUsers([FromQuery, DefaultValue(0)] int skip = 0, [FromQuery, DefaultValue(50)] int take = 50)
    {
        var users = await _context.Users
            .Skip(skip)
            .Take(take)
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.Email,
                u.Role,
                u.IsActive,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Retrieved {users.Count} users",
            Data = users.Cast<object>().ToList()
        });
    }

    [HttpPut("users/{userId}/activate")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> ActivateUser(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new ApiResponse<object> { Success = false, Message = "User not found" });

        user.IsActive = true;
        await _context.SaveChangesAsync();

        _logger.LogInformation("User activated: {UserId}", userId);
        return Ok(new ApiResponse<object> { Success = true, Message = "User activated successfully" });
    }

    [HttpPut("users/{userId}/deactivate")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> DeactivateUser(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new ApiResponse<object> { Success = false, Message = "User not found" });

        user.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("User deactivated: {UserId}", userId);
        return Ok(new ApiResponse<object> { Success = true, Message = "User deactivated successfully" });
    }

    [HttpGet("tags")]
    [ProducesResponseType(typeof(ApiResponse<List<object>>), 200)]
    public async Task<IActionResult> GetAllTags()
    {
        var tags = await _context.Tags
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.Description,
                t.IsActive,
                t.CreatedAt
            })
            .ToListAsync();

        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Retrieved {tags.Count} tags",
            Data = tags.Cast<object>().ToList()
        });
    }

    [HttpPost("tags")]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    public async Task<IActionResult> CreateTag([FromBody] CreateTagRequest request)
    {
        var existingTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == request.Name);
        if (existingTag != null)
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Tag already exists" });

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Tag created: {TagId} - {TagName}", tag.Id, tag.Name);

        return Created($"/api/tags/{tag.Id}", new ApiResponse<object>
        {
            Success = true,
            Message = "Tag created successfully",
            Data = new { tag.Id, tag.Name }
        });
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(ApiResponse<List<object>>), 200)]
    public async Task<IActionResult> GetAuditLogs([FromQuery, DefaultValue(0)] int skip = 0, [FromQuery, DefaultValue(100)] int take = 100)
    {
        var logs = await _context.AuditLogs
            .Skip(skip)
            .Take(take)
            .OrderByDescending(a => a.Timestamp)
            .Select(a => new
            {
                a.Id,
                a.UserId,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Timestamp
            })
            .ToListAsync();

        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Retrieved {logs.Count} audit logs",
            Data = logs.Cast<object>().ToList()
        });
    }

    [HttpGet("statistics")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public async Task<IActionResult> GetStatistics()
    {
        var totalUsers = await _context.Users.CountAsync();
        var activeStudents = await _context.StudentProfiles.CountAsync(s => s.User.IsActive);
        var activeTeachers = await _context.TeacherProfiles.CountAsync(t => t.User.IsActive);
        var totalTags = await _context.Tags.CountAsync();
        var totalAnnouncements = await _context.Announcements.CountAsync();
        var totalEvents = await _context.Events.CountAsync();

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "System statistics",
            Data = new
            {
                TotalUsers = totalUsers,
                ActiveStudents = activeStudents,
                ActiveTeachers = activeTeachers,
                TotalTags = totalTags,
                TotalAnnouncements = totalAnnouncements,
                TotalEvents = totalEvents
            }
        });
    }
}
