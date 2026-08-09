using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Common;

namespace VSBians.API.Controllers;

/// <summary>
/// Health and readiness check endpoints.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Tags("Health")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HealthController> _logger;

    public HealthController(ApplicationDbContext context, ILogger<HealthController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Basic liveness probe — confirms the API process is running.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<HealthDto>), 200)]
    public IActionResult Get()
    {
        var result = new HealthDto
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Version = "1.0.0",
            Application = "VSBians API"
        };

        return Ok(ApiResponse<HealthDto>.Ok(result, "VSBians API is running"));
    }

    /// <summary>
    /// Readiness probe — confirms the API can reach PostgreSQL.
    /// </summary>
    [HttpGet("db")]
    [ProducesResponseType(typeof(ApiResponse<HealthDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 503)]
    public async Task<IActionResult> GetDbHealth()
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();

            if (!canConnect)
            {
                return StatusCode(503,
                    ApiResponse<object>.Fail("Database is not reachable", 503));
            }

            var result = new HealthDto
            {
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Version = "1.0.0",
                Application = "VSBians API",
                DatabaseConnected = true
            };

            return Ok(ApiResponse<HealthDto>.Ok(result, "Database connection is healthy"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed");

            return StatusCode(503,
                ApiResponse<object>.Fail("Database health check failed", 503));
        }
    }
}

public class HealthDto
{
    public string Status { get; set; } = string.Empty;
    public string Application { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool? DatabaseConnected { get; set; }
}
