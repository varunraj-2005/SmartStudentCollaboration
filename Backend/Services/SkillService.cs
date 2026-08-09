using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Student;
using VSBians.API.Entities;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class SkillService : ISkillService
{
    private readonly ApplicationDbContext _db;
    public SkillService(ApplicationDbContext db) => _db = db;

    public async Task<List<SkillDto>> GetAllAsync() =>
        await _db.Skills.AsNoTracking().OrderBy(s => s.Name)
            .Select(s => new SkillDto { Id = s.Id, Name = s.Name, Description = s.Description })
            .ToListAsync();

    public async Task<SkillDto> GetByIdAsync(Guid id)
    {
        var s = await _db.Skills.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"Skill {id} not found.");
        return new SkillDto { Id = s.Id, Name = s.Name, Description = s.Description };
    }

    public async Task<SkillDto> CreateAsync(CreateSkillRequest request)
    {
        if (await _db.Skills.AnyAsync(s => s.Name == request.Name.Trim()))
            throw new ArgumentException($"Skill '{request.Name}' already exists.");

        var skill = new Skill { Id = Guid.NewGuid(), Name = request.Name.Trim(), Description = request.Description };
        await _db.Skills.AddAsync(skill);
        await _db.SaveChangesAsync();
        return new SkillDto { Id = skill.Id, Name = skill.Name, Description = skill.Description };
    }
}
