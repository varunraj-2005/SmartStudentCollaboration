using System.ComponentModel.DataAnnotations;

namespace VSBians.API.DTOs.Tag;

// ─── Tag CRUD ─────────────────────────────────────────────────────────────────

public class TagDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int StudentCount { get; set; }
}

public class CreateTagRequest
{
    [Required]
    [MaxLength(100)]
    [RegularExpression(@"^[A-Z0-9_]+$",
        ErrorMessage = "Tag name must be UPPER_SNAKE_CASE (letters, numbers, underscores only).")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class UpdateTagRequest
{
    [MaxLength(500)]
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

// ─── Student-Tag assignment ───────────────────────────────────────────────────

public class AssignTagRequest
{
    /// <summary>Optional note explaining why the tag was assigned.</summary>
    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class TagStudentsResponse
{
    public Guid TagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    public int TotalStudents { get; set; }
    public List<TaggedStudentDto> Students { get; set; } = new();
}

public class TaggedStudentDto
{
    public Guid StudentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string AssignedSource { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
}

// ─── Tag audit ────────────────────────────────────────────────────────────────

public class TagAuditDto
{
    public Guid Id { get; set; }
    public Guid TagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string PerformedByName { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
    public string? Notes { get; set; }
}
