using VSBians.API.Enums;

namespace VSBians.API.DTOs.Student;

// ─── Responses ────────────────────────────────────────────────────────────────

public class StudentProfileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Section { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Bio { get; set; }
    public string? CareerGoal { get; set; }
    public bool PlacementInterest { get; set; }
    public bool HigherStudiesInterest { get; set; }
    public List<StudentSkillDto> Skills { get; set; } = new();
    public List<StudentTagDto> Tags { get; set; } = new();
    public CareerProfileDto? CareerProfile { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class StudentSummaryDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Section { get; set; } = string.Empty;
}

public class StudentSkillDto
{
    public Guid Id { get; set; }
    public Guid SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string Proficiency { get; set; } = string.Empty;
}

public class StudentTagDto
{
    public Guid TagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
}

// ─── Requests ─────────────────────────────────────────────────────────────────

public class UpdateStudentProfileRequest
{
    public string? Phone { get; set; }
    public string? Bio { get; set; }
    public string? CareerGoal { get; set; }
    public bool? PlacementInterest { get; set; }
    public bool? HigherStudiesInterest { get; set; }
}

public class AddSkillRequest
{
    public Guid SkillId { get; set; }
    public SkillProficiency Proficiency { get; set; } = SkillProficiency.Beginner;
}

public class UpdateSkillRequest
{
    public SkillProficiency Proficiency { get; set; }
}
