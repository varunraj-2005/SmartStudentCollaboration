using System.ComponentModel.DataAnnotations;
using VSBians.API.Enums;

namespace VSBians.API.DTOs.Auth;

// ─── Requests ─────────────────────────────────────────────────────────────────

public class RegisterRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    /// <summary>Required when Role = Student.</summary>
    public StudentRegistrationData? StudentData { get; set; }

    /// <summary>Required when Role = Teacher.</summary>
    public TeacherRegistrationData? TeacherData { get; set; }
}

public class StudentRegistrationData
{
    [Required]
    [MaxLength(50)]
    public string RollNumber { get; set; } = string.Empty;

    [Required]
    public Guid DepartmentId { get; set; }

    [Required]
    [Range(1, 4)]
    public int Year { get; set; }

    [MaxLength(10)]
    public string Section { get; set; } = "A";
}

public class TeacherRegistrationData
{
    [Required]
    [MaxLength(50)]
    public string EmployeeId { get; set; } = string.Empty;

    [Required]
    public Guid DepartmentId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Designation { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

// ─── Responses ────────────────────────────────────────────────────────────────

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = null!;
}

public class UserDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
