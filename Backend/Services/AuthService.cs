using Microsoft.EntityFrameworkCore;
using VSBians.API.Authentication;
using VSBians.API.Data;
using VSBians.API.DTOs.Auth;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Helpers;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

/// <summary>
/// Core authentication service. Handles registration, login, JWT issuance,
/// refresh token rotation, and logout. All business logic lives here — the
/// controller only routes and returns HTTP responses.
/// </summary>
public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly JwtTokenGenerator _jwt;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        ApplicationDbContext db,
        JwtTokenGenerator jwt,
        ILogger<AuthService> logger)
    {
        _db     = db;
        _jwt    = jwt;
        _logger = logger;
    }

    // ─── Register ─────────────────────────────────────────────────────────────

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress)
    {
        // Admins cannot be self-registered — must be created by an existing admin
        if (request.Role == UserRole.Admin)
            throw new InvalidOperationException("Admin accounts cannot be self-registered.");

        // Normalise email: trim + lowercase for consistent uniqueness checks
        var email = request.Email.Trim().ToLowerInvariant();

        var exists = await _db.Users
            .AnyAsync(u => u.Email == email);

        if (exists)
            throw new ArgumentException($"An account with email '{email}' already exists.");

        // Validate role-specific data is provided
        if (request.Role == UserRole.Student)
        {
            if (request.StudentData is null)
                throw new InvalidOperationException("Student registration data (roll number, department, year) is required.");

            // Validate department exists
            var deptExists = await _db.Departments
                .AnyAsync(d => d.Id == request.StudentData.DepartmentId && d.IsActive);
            if (!deptExists)
                throw new ArgumentException("The specified department does not exist or is inactive.");

            // Validate roll number is unique
            var rollExists = await _db.StudentProfiles
                .AnyAsync(sp => sp.RollNumber == request.StudentData.RollNumber);
            if (rollExists)
                throw new ArgumentException($"Roll number '{request.StudentData.RollNumber}' is already registered.");
        }

        if (request.Role == UserRole.Teacher)
        {
            if (request.TeacherData is null)
                throw new InvalidOperationException("Teacher registration data (employee ID, department, designation) is required.");

            var deptExists = await _db.Departments
                .AnyAsync(d => d.Id == request.TeacherData.DepartmentId && d.IsActive);
            if (!deptExists)
                throw new ArgumentException("The specified department does not exist or is inactive.");

            var empExists = await _db.TeacherProfiles
                .AnyAsync(tp => tp.EmployeeId == request.TeacherData.EmployeeId);
            if (empExists)
                throw new ArgumentException($"Employee ID '{request.TeacherData.EmployeeId}' is already registered.");
        }

        // Create the base User record
        var user = new User
        {
            Id           = Guid.NewGuid(),
            Name         = request.Name.Trim(),
            Email        = email,
            PasswordHash = PasswordHelper.Hash(request.Password),
            Role         = request.Role,
            IsActive     = true
        };

        await _db.Users.AddAsync(user);

        // Create the role-specific profile in the same transaction
        if (request.Role == UserRole.Student && request.StudentData is not null)
        {
            var profile = new StudentProfile
            {
                Id           = Guid.NewGuid(),
                UserId       = user.Id,
                RollNumber   = request.StudentData.RollNumber.Trim().ToUpperInvariant(),
                DepartmentId = request.StudentData.DepartmentId,
                Year         = request.StudentData.Year,
                Section      = request.StudentData.Section.Trim().ToUpperInvariant()
            };
            await _db.StudentProfiles.AddAsync(profile);
        }

        if (request.Role == UserRole.Teacher && request.TeacherData is not null)
        {
            var profile = new TeacherProfile
            {
                Id           = Guid.NewGuid(),
                UserId       = user.Id,
                EmployeeId   = request.TeacherData.EmployeeId.Trim().ToUpperInvariant(),
                DepartmentId = request.TeacherData.DepartmentId,
                Designation  = request.TeacherData.Designation.Trim()
            };
            await _db.TeacherProfiles.AddAsync(profile);
        }

        // Issue tokens before saving so we store the refresh token atomically
        var (accessToken, refreshToken) = await IssueTokenPairAsync(user, ipAddress);

        await _db.SaveChangesAsync();

        _logger.LogInformation("User registered: {Email} as {Role}", email, request.Role);

        return BuildAuthResponse(user, accessToken, refreshToken);
    }

    // ─── Login ────────────────────────────────────────────────────────────────

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        // Use a constant-time message — do not reveal whether email exists
        if (user is null || !PasswordHelper.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("This account has been deactivated. Contact admin.");

        // Revoke all old refresh tokens for this user on a new login
        // (optional — keeps sessions tightly controlled)
        // Commented out to allow multi-device logins:
        // await RevokeAllUserTokensAsync(user.Id);

        var (accessToken, refreshToken) = await IssueTokenPairAsync(user, ipAddress);

        await _db.SaveChangesAsync();

        _logger.LogInformation("User logged in: {Email}", email);

        return BuildAuthResponse(user, accessToken, refreshToken);
    }

    // ─── Refresh ──────────────────────────────────────────────────────────────

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress)
    {
        var storedToken = await _db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (storedToken is null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        if (storedToken.IsRevoked)
        {
            // Detected refresh token reuse — revoke entire family as a security measure
            _logger.LogWarning(
                "Refresh token reuse detected for user {UserId}. Revoking all tokens.",
                storedToken.UserId);
            await RevokeAllUserTokensAsync(storedToken.UserId);
            await _db.SaveChangesAsync();
            throw new UnauthorizedAccessException("Refresh token has already been used. Please log in again.");
        }

        if (storedToken.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");

        if (!storedToken.User.IsActive)
            throw new UnauthorizedAccessException("This account has been deactivated.");

        // Rotate: revoke the old token
        storedToken.IsRevoked = true;
        storedToken.RevokedAt = DateTime.UtcNow;

        // Issue a new pair
        var (accessToken, newRefreshToken) = await IssueTokenPairAsync(storedToken.User, ipAddress);

        await _db.SaveChangesAsync();

        _logger.LogInformation("Token refreshed for user: {UserId}", storedToken.UserId);

        return BuildAuthResponse(storedToken.User, accessToken, newRefreshToken);
    }

    // ─── Logout ───────────────────────────────────────────────────────────────

    public async Task LogoutAsync(string refreshToken)
    {
        var storedToken = await _db.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken && !rt.IsRevoked);

        if (storedToken is null) return; // Already revoked or not found — silent success

        storedToken.IsRevoked = true;
        storedToken.RevokedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("User logged out, token revoked for user: {UserId}", storedToken.UserId);
    }

    // ─── Get current user ─────────────────────────────────────────────────────

    public async Task<UserDto> GetCurrentUserAsync(Guid userId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            throw new KeyNotFoundException("User not found.");

        return MapToUserDto(user);
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Generates a new access token + refresh token and persists the refresh token.
    /// Call SaveChangesAsync after this.
    /// </summary>
    private async Task<(string accessToken, string refreshToken)> IssueTokenPairAsync(
        User user, string? ipAddress)
    {
        var accessToken  = _jwt.GenerateAccessToken(user);
        var rawRefresh   = _jwt.GenerateRefreshToken();

        var refreshEntity = new RefreshToken
        {
            Id           = Guid.NewGuid(),
            UserId       = user.Id,
            Token        = rawRefresh,
            ExpiresAt    = _jwt.GetRefreshTokenExpiry(),
            CreatedByIp  = ipAddress
        };

        await _db.RefreshTokens.AddAsync(refreshEntity);

        return (accessToken, rawRefresh);
    }

    /// <summary>
    /// Revokes all active refresh tokens for a user.
    /// Used on reuse detection to invalidate all sessions.
    /// </summary>
    private async Task RevokeAllUserTokensAsync(Guid userId)
    {
        var activeTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ToListAsync();

        foreach (var token in activeTokens)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
        }
    }

    private AuthResponse BuildAuthResponse(User user, string accessToken, string refreshToken)
        => new()
        {
            AccessToken  = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt    = _jwt.GetAccessTokenExpiry(),
            User         = MapToUserDto(user)
        };

    private static UserDto MapToUserDto(User user)
        => new()
        {
            Id       = user.Id,
            Name     = user.Name,
            Email    = user.Email,
            Role     = user.Role.ToString(),
            IsActive = user.IsActive
        };
}
