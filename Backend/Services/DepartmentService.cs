using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Student;
using VSBians.API.Entities;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _db;
    public DepartmentService(ApplicationDbContext db) => _db = db;

    public async Task<List<DepartmentDto>> GetAllAsync()
    {
        return await _db.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => Map(d))
            .ToListAsync();
    }

    public async Task<DepartmentDto> GetByIdAsync(Guid id)
    {
        var dept = await _db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id)
            ?? throw new KeyNotFoundException($"Department {id} not found.");
        return Map(dept);
    }

    public async Task<DepartmentDto> CreateAsync(string name, string code)
    {
        var codeUpper = code.Trim().ToUpperInvariant();
        if (await _db.Departments.AnyAsync(d => d.Code == codeUpper))
            throw new ArgumentException($"Department code '{codeUpper}' already exists.");

        var dept = new Department { Id = Guid.NewGuid(), Name = name.Trim(), Code = codeUpper };
        await _db.Departments.AddAsync(dept);
        await _db.SaveChangesAsync();
        return Map(dept);
    }

    public async Task<DepartmentDto> UpdateAsync(Guid id, string name, string code, bool isActive)
    {
        var dept = await _db.Departments.FindAsync(id)
            ?? throw new KeyNotFoundException($"Department {id} not found.");
        dept.Name     = name.Trim();
        dept.Code     = code.Trim().ToUpperInvariant();
        dept.IsActive = isActive;
        await _db.SaveChangesAsync();
        return Map(dept);
    }

    private static DepartmentDto Map(Department d) =>
        new() { Id = d.Id, Name = d.Name, Code = d.Code, IsActive = d.IsActive };
}
