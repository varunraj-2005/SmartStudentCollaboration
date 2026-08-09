using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// Extended profile information for teachers. One-to-one with User.
/// </summary>
public class TeacherProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Unique employee/staff ID.</summary>
    public string EmployeeId { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public string Designation { get; set; } = string.Empty;
}
