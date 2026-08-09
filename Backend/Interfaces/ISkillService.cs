using VSBians.API.DTOs.Student;

namespace VSBians.API.Interfaces;

public interface ISkillService
{
    Task<List<SkillDto>> GetAllAsync();
    Task<SkillDto> GetByIdAsync(Guid id);
    Task<SkillDto> CreateAsync(CreateSkillRequest request);
}
