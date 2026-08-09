using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VSBians.API.DTOs.Auth;
using VSBians.API.DTOs.Common;
using VSBians.API.Interfaces;
using System.Security.Claims;

namespace VSBians.API.Controllers;

/// <summary>
/// Authentication endpoints: register, login, token refresh, logout, and current user.
/// All business logic is delegated to IAuthService.
/// </summary>
[ApiController]
[Route("api/auth")]
[Tags("Authentication")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger      = logger;
    }

    /// <summary>
    /// Register a new Student or Teacher account.
    /// Admin accounts cannot be self-registered.
    /// </summary>
    /// <remarks>
    /// For Role = Student, provide studentData (rollNumber, departmentId, year, section).
    /// For Role = Teacher, provide teacherData (employeeId, departmentId, designation).
    ///
    /// Example student request:
    ///
    ///     POST /api/auth/register
    ///     {
    ///       "name": "Alice Johnson",
    ///       "email": "alice@example.com",
    ///       "password": "SecurePass@123",
    ///       "role": "Student",
    ///       "studentData": {
    ///         "rollNumber": "IT2024001",
    ///         "departmentId": "...",
    ///         "year": 4,
    ///         "section": "A"
    ///       }
    ///     }
    /// </remarks>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 409)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail(
                "Validation failed",
                400,
                ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList()));

        var ipAddress = GetClientIp();

        try
        {
            var result = await _authService.RegisterAsync(request, ipAddress);
            return StatusCode(201, ApiResponse<AuthResponse>.Created(result, "Account created successfully"));
        }
        catch (ArgumentException ex)
        {
            return Conflict(ApiResponse<object>.Conflict(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Login with email and password. Returns a JWT access token and a refresh token.
    /// </summary>
    /// <remarks>
    /// Store the refreshToken securely (HttpOnly cookie or secure storage).
    /// The accessToken expires in 60–120 minutes (configurable).
    /// Use POST /api/auth/refresh to get a new pair before expiry.
    /// </remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail(
                "Validation failed",
                400,
                ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList()));

        var ipAddress = GetClientIp();

        try
        {
            var result = await _authService.LoginAsync(request, ipAddress);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Login successful"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse<object>.Unauthorized(ex.Message));
        }
    }

    /// <summary>
    /// Exchange a valid refresh token for a new access token + refresh token pair.
    /// Each refresh token can only be used once (rotation). Reuse triggers full revocation.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail(
                "Validation failed",
                400,
                ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList()));

        var ipAddress = GetClientIp();

        try
        {
            var result = await _authService.RefreshTokenAsync(request.RefreshToken, ipAddress);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Token refreshed successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse<object>.Unauthorized(ex.Message));
        }
    }

    /// <summary>
    /// Revoke a refresh token, logging the user out of that session.
    /// Safe to call even if the token is already revoked.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail(
                "Validation failed",
                400,
                ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList()));

        await _authService.LogoutAsync(request.RefreshToken);
        return Ok(ApiResponse.Ok("Logged out successfully"));
    }

    /// <summary>
    /// Returns the profile of the currently authenticated user.
    /// Requires a valid Bearer token.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    public async Task<IActionResult> Me()
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized(ApiResponse<object>.Unauthorized());

        try
        {
            var user = await _authService.GetCurrentUserAsync(userId);
            return Ok(ApiResponse<UserDto>.Ok(user));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.NotFound(ex.Message));
        }
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Extracts the authenticated user's ID from JWT claims.</summary>
    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirstValue("userId")
                 ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? User.FindFirstValue("sub");

        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }

    /// <summary>Extracts the real client IP, respecting X-Forwarded-For for proxies.</summary>
    private string? GetClientIp()
    {
        var forwarded = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
            return forwarded.Split(',')[0].Trim();

        return HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}
