using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// Academic department. e.g. Information Technology, Computer Science.
/// </summary>
public class Department : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Short code, e.g. IT, CSE, ECE, MECH. Must be unique.</summary>
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<StudentProfile> StudentProfiles { get; set; } = new List<StudentProfile>();
    public ICollection<TeacherProfile> TeacherProfiles { get; set; } = new List<TeacherProfile>();
}
