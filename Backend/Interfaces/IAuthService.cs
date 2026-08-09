using VSBians.API.DTOs.Auth;

namespace VSBians.API.Interfaces;

/// <summary>
/// Handles all authentication operations: registration, login,
/// token refresh, and logout. Business logic lives in the implementation,
/// not in the controller.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Registers a new user. Creates the User record plus StudentProfile or
    /// TeacherProfile depending on the requested role.
    /// Throws ArgumentException if email already exists.
    /// Throws InvalidOperationException if required role-specific data is missing.
    /// </summary>
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress);

    /// <summary>
    /// Authenticates a user by email + password.
    /// Returns a fresh access token + refresh token pair on success.
    /// Throws UnauthorizedAccessException on invalid credentials or inactive account.
    /// </summary>
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress);

    /// <summary>
    /// Validates an existing refresh token, revokes it, and issues a new token pair.
    /// Implements refresh token rotation — each token can only be used once.
    /// Throws UnauthorizedAccessException if token is invalid, expired, or revoked.
    /// </summary>
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress);

    /// <summary>
    /// Revokes a refresh token, effectively logging the user out of that session.
    /// Silently succeeds if the token is already revoked or not found.
    /// </summary>
    Task LogoutAsync(string refreshToken);

    /// <summary>
    /// Returns the currently authenticated user's profile.
    /// Throws KeyNotFoundException if the userId is not found.
    /// </summary>
    Task<UserDto> GetCurrentUserAsync(Guid userId);
}
