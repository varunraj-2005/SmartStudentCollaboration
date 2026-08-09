using VSBians.API.Enums;

namespace VSBians.API.Entities;

/// <summary>
/// Junction entity linking a student to a skill with a proficiency level.
/// Composite unique constraint: (StudentId, SkillId).
/// </summary>
public class StudentSkill
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    public SkillProficiency Proficiency { get; set; } = SkillProficiency.Beginner;

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
