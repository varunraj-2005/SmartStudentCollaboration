using VSBians.API.Entities.Base;

namespace VSBians.API.Entities;

/// <summary>
/// Extended profile information for students. One-to-one with User.
/// </summary>
public class StudentProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Unique college roll number.</summary>
    public string RollNumber { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    /// <summary>Academic year: 1, 2, 3, or 4.</summary>
    public int Year { get; set; }

    public string Section { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Bio { get; set; }
    public string? CareerGoal { get; set; }
    public bool PlacementInterest { get; set; }
    public bool HigherStudiesInterest { get; set; }

    // Navigation properties
    public CareerProfile? CareerProfile { get; set; }
    public ICollection<StudentSkill> StudentSkills { get; set; } = new List<StudentSkill>();
    public ICollection<StudentTag> StudentTags { get; set; } = new List<StudentTag>();
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
    public ICollection<EventRegistration> EventRegistrations { get; set; } = new List<EventRegistration>();
    public ICollection<StudentTask> Tasks { get; set; } = new List<StudentTask>();
    public ICollection<TagAudit> TagAudits { get; set; } = new List<TagAudit>();
}
