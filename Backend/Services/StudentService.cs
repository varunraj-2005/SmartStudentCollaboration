using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Common;
using VSBians.API.DTOs.Student;
using VSBians.API.Entities;
using VSBians.API.Helpers;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class StudentService : IStudentService
{
    private readonly ApplicationDbContext _db;
    public StudentService(ApplicationDbContext db) => _db = db;

    // ─── Profile ──────────────────────────────────────────────────────────────

    public async Task<StudentProfileDto> GetProfileAsync(Guid studentId)
    {
        var profile = await LoadProfileAsync(studentId);
        return MapToDto(profile);
    }

    public async Task<StudentProfileDto> GetProfileByUserIdAsync(Guid userId)
    {
        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.StudentSkills).ThenInclude(ss => ss.Skill)
            .Include(s => s.StudentTags).ThenInclude(st => st.Tag)
            .Include(s => s.CareerProfile)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (profile is null)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                throw new KeyNotFoundException("User not found.");

            var dept = await _db.Departments.FirstOrDefaultAsync(d => d.IsActive);
            if (dept is null)
            {
                dept = new Entities.Department { Id = Guid.NewGuid(), Name = "General Science & Engineering", Code = "GSE", IsActive = true };
                await _db.Departments.AddAsync(dept);
                await _db.SaveChangesAsync();
            }

            var newProfile = new StudentProfile
            {
                Id           = Guid.NewGuid(),
                UserId       = user.Id,
                RollNumber   = "STU-" + user.Id.ToString()[..6].ToUpperInvariant(),
                DepartmentId = dept.Id,
                Year         = 1,
                Section      = "A"
            };
            await _db.StudentProfiles.AddAsync(newProfile);
            await _db.SaveChangesAsync();

            return await GetProfileAsync(newProfile.Id);
        }

        return MapToDto(profile);
    }

    public async Task<PagedResponse<StudentSummaryDto>> GetAllStudentsAsync(
        int page, int pageSize, string? search, Guid? departmentId, int? year)
    {
        var query = _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Department)
            .Where(s => s.User.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(s =>
                s.User.Name.ToLower().Contains(term) ||
                s.RollNumber.ToLower().Contains(term) ||
                s.User.Email.ToLower().Contains(term));
        }
        if (departmentId.HasValue)
            query = query.Where(s => s.DepartmentId == departmentId);
        if (year.HasValue)
            query = query.Where(s => s.Year == year);

        var total = await query.CountAsync();
        var skip  = PaginationHelper.CalculateSkip(page, pageSize);
        var items = await query.OrderBy(s => s.User.Name)
            .Skip(skip).Take(pageSize)
            .Select(s => new StudentSummaryDto
            {
                Id             = s.Id,
                UserId         = s.UserId,
                Name           = s.User.Name,
                Email          = s.User.Email,
                RollNumber     = s.RollNumber,
                DepartmentName = s.Department.Name,
                Year           = s.Year,
                Section        = s.Section
            }).ToListAsync();

        return PagedResponse<StudentSummaryDto>.Create(items, total, page, pageSize);
    }

    public async Task<StudentProfileDto> UpdateProfileAsync(
        Guid studentId, UpdateStudentProfileRequest request, Guid requestingUserId)
    {
        var profile = await _db.StudentProfiles
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new KeyNotFoundException("Student profile not found.");

        // Only the student themselves or an admin can update
        if (profile.UserId != requestingUserId)
        {
            var requester = await _db.Users.FindAsync(requestingUserId);
            if (requester?.Role != Enums.UserRole.Admin)
                throw new UnauthorizedAccessException("You can only update your own profile.");
        }

        if (request.Phone              is not null) profile.Phone               = request.Phone;
        if (request.Bio                is not null) profile.Bio                 = request.Bio;
        if (request.CareerGoal         is not null) profile.CareerGoal          = request.CareerGoal;
        if (request.PlacementInterest  is not null) profile.PlacementInterest   = request.PlacementInterest.Value;
        if (request.HigherStudiesInterest is not null) profile.HigherStudiesInterest = request.HigherStudiesInterest.Value;

        await _db.SaveChangesAsync();

        return await GetProfileAsync(studentId);
    }

    // ─── Skills ───────────────────────────────────────────────────────────────

    public async Task<List<StudentSkillDto>> GetSkillsAsync(Guid studentId)
    {
        return await _db.StudentSkills
            .AsNoTracking()
            .Include(ss => ss.Skill)
            .Where(ss => ss.StudentId == studentId)
            .Select(ss => new StudentSkillDto
            {
                Id          = ss.Id,
                SkillId     = ss.SkillId,
                SkillName   = ss.Skill.Name,
                Proficiency = ss.Proficiency.ToString()
            }).ToListAsync();
    }

    public async Task<StudentSkillDto> AddSkillAsync(
        Guid studentId, AddSkillRequest request, Guid requestingUserId)
    {
        await GuardOwnerOrAdminAsync(studentId, requestingUserId);

        if (!await _db.Skills.AnyAsync(s => s.Id == request.SkillId))
            throw new KeyNotFoundException("Skill not found.");

        if (await _db.StudentSkills.AnyAsync(ss => ss.StudentId == studentId && ss.SkillId == request.SkillId))
            throw new ArgumentException("Skill already added to this student.");

        var ss = new StudentSkill
        {
            Id          = Guid.NewGuid(),
            StudentId   = studentId,
            SkillId     = request.SkillId,
            Proficiency = request.Proficiency
        };
        await _db.StudentSkills.AddAsync(ss);
        await _db.SaveChangesAsync();

        var skill = await _db.Skills.FindAsync(request.SkillId);
        return new StudentSkillDto
        {
            Id          = ss.Id,
            SkillId     = ss.SkillId,
            SkillName   = skill!.Name,
            Proficiency = ss.Proficiency.ToString()
        };
    }

    public async Task UpdateSkillAsync(
        Guid studentId, Guid skillId, UpdateSkillRequest request, Guid requestingUserId)
    {
        await GuardOwnerOrAdminAsync(studentId, requestingUserId);
        var ss = await _db.StudentSkills
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.SkillId == skillId)
            ?? throw new KeyNotFoundException("Skill not found on this student.");
        ss.Proficiency = request.Proficiency;
        await _db.SaveChangesAsync();
    }

    public async Task RemoveSkillAsync(Guid studentId, Guid skillId, Guid requestingUserId)
    {
        await GuardOwnerOrAdminAsync(studentId, requestingUserId);
        var ss = await _db.StudentSkills
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.SkillId == skillId)
            ?? throw new KeyNotFoundException("Skill not found on this student.");
        _db.StudentSkills.Remove(ss);
        await _db.SaveChangesAsync();
    }

    // ─── Career profile ───────────────────────────────────────────────────────

    public async Task<CareerProfileDto> UpsertCareerProfileAsync(
        Guid studentId, UpsertCareerProfileRequest request, Guid requestingUserId)
    {
        await GuardOwnerOrAdminAsync(studentId, requestingUserId);

        var cp = await _db.CareerProfiles.FirstOrDefaultAsync(c => c.StudentId == studentId);
        if (cp is null)
        {
            cp = new CareerProfile { Id = Guid.NewGuid(), StudentId = studentId };
            await _db.CareerProfiles.AddAsync(cp);
        }
        cp.PreferredJobRoles           = request.PreferredJobRoles;
        cp.PreferredTechnologies       = request.PreferredTechnologies;
        cp.PlacementInterested         = request.PlacementInterested;
        cp.HigherStudiesInterested     = request.HigherStudiesInterested;
        cp.EntrepreneurshipInterested  = request.EntrepreneurshipInterested;
        cp.PreferredIndustries         = request.PreferredIndustries;
        cp.UpdatedAt                   = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return MapCareer(cp);
    }

    public async Task<CareerProfileDto?> GetCareerProfileAsync(Guid studentId)
    {
        var cp = await _db.CareerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.StudentId == studentId);
        return cp is null ? null : MapCareer(cp);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private async Task GuardOwnerOrAdminAsync(Guid studentId, Guid requestingUserId)
    {
        var profile = await _db.StudentProfiles.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new KeyNotFoundException("Student not found.");

        if (profile.UserId == requestingUserId) return;

        var requester = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == requestingUserId);
        if (requester?.Role != Enums.UserRole.Admin)
            throw new UnauthorizedAccessException("Access denied.");
    }

    private async Task<StudentProfile> LoadProfileAsync(Guid studentId) =>
        await _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.StudentSkills).ThenInclude(ss => ss.Skill)
            .Include(s => s.StudentTags).ThenInclude(st => st.Tag)
            .Include(s => s.CareerProfile)
            .FirstOrDefaultAsync(s => s.Id == studentId)
        ?? throw new KeyNotFoundException("Student profile not found.");

    private static StudentProfileDto MapToDto(StudentProfile s) => new()
    {
        Id                   = s.Id,
        UserId               = s.UserId,
        Name                 = s.User.Name,
        Email                = s.User.Email,
        RollNumber           = s.RollNumber,
        DepartmentId         = s.DepartmentId,
        DepartmentName       = s.Department?.Name ?? string.Empty,
        Year                 = s.Year,
        Section              = s.Section,
        Phone                = s.Phone,
        Bio                  = s.Bio,
        CareerGoal           = s.CareerGoal,
        PlacementInterest    = s.PlacementInterest,
        HigherStudiesInterest = s.HigherStudiesInterest,
        Skills               = s.StudentSkills.Select(ss => new StudentSkillDto
        {
            Id          = ss.Id,
            SkillId     = ss.SkillId,
            SkillName   = ss.Skill.Name,
            Proficiency = ss.Proficiency.ToString()
        }).ToList(),
        Tags                 = s.StudentTags.Select(st => new StudentTagDto
        {
            TagId       = st.TagId,
            TagName     = st.Tag.Name,
            Description = st.Tag.Description,
            Source      = st.Source.ToString(),
            AssignedAt  = st.AssignedAt
        }).ToList(),
        CareerProfile        = s.CareerProfile == null ? null : MapCareer(s.CareerProfile),
        CreatedAt            = s.CreatedAt
    };

    private static CareerProfileDto MapCareer(CareerProfile cp) => new()
    {
        Id                        = cp.Id,
        PreferredJobRoles         = cp.PreferredJobRoles,
        PreferredTechnologies     = cp.PreferredTechnologies,
        PlacementInterested       = cp.PlacementInterested,
        HigherStudiesInterested   = cp.HigherStudiesInterested,
        EntrepreneurshipInterested = cp.EntrepreneurshipInterested,
        PreferredIndustries       = cp.PreferredIndustries
    };
}
