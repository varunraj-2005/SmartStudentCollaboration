namespace VSBians.API.DTOs.Student;

public class CareerProfileDto
{
    public Guid Id { get; set; }
    public string? PreferredJobRoles { get; set; }
    public string? PreferredTechnologies { get; set; }
    public bool PlacementInterested { get; set; }
    public bool HigherStudiesInterested { get; set; }
    public bool EntrepreneurshipInterested { get; set; }
    public string? PreferredIndustries { get; set; }
}

public class UpsertCareerProfileRequest
{
    public string? PreferredJobRoles { get; set; }
    public string? PreferredTechnologies { get; set; }
    public bool PlacementInterested { get; set; }
    public bool HigherStudiesInterested { get; set; }
    public bool EntrepreneurshipInterested { get; set; }
    public string? PreferredIndustries { get; set; }
}

public class DepartmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class SkillDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateSkillRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
