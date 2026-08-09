namespace VSBians.API.DTOs.Teacher;

public class TeacherProfileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UpdateTeacherProfileRequest
{
    public string? Designation { get; set; }
    public Guid? DepartmentId { get; set; }
}
