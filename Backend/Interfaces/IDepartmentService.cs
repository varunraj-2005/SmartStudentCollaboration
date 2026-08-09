using VSBians.API.DTOs.Student;

namespace VSBians.API.Interfaces;

public interface IDepartmentService
{
    Task<List<DepartmentDto>> GetAllAsync();
    Task<DepartmentDto> GetByIdAsync(Guid id);
    Task<DepartmentDto> CreateAsync(string name, string code);
    Task<DepartmentDto> UpdateAsync(Guid id, string name, string code, bool isActive);
}
