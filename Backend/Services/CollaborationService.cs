using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Collaboration;
using VSBians.API.Entities;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class CollaborationService : ICollaborationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CollaborationService> _logger;

    public CollaborationService(ApplicationDbContext context, ILogger<CollaborationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CollaborationRequestDto> CreateAsync(Guid createdBy, CreateCollaborationRequest request)
    {
        var collaboration = new CollaborationRequest
        {
            Id = Guid.NewGuid(),
            ProjectTitle = request.ProjectTitle,
            Description = request.Description,
            RequiredSkills = request.RequiredSkills,
            NumberOfMembers = request.NumberOfMembers,
            Deadline = request.Deadline,
            CreatedBy = createdBy,
            IsActive = true
        };

        _context.CollaborationRequests.Add(collaboration);
        await _context.SaveChangesAsync();

        // Add creator as first member
        var projectMember = new ProjectMember
        {
            Id = Guid.NewGuid(),
            RequestId = collaboration.Id,
            StudentId = createdBy,
            JoinedAt = DateTime.UtcNow
        };

        _context.ProjectMembers.Add(projectMember);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Collaboration request created: {CollaborationId} by {CreatorId}",
            collaboration.Id, createdBy);

        return await MapToDtoAsync(collaboration);
    }

    public async Task<CollaborationRequestDto?> GetByIdAsync(Guid id)
    {
        var collaboration = await _context.CollaborationRequests
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);

        return collaboration == null ? null : await MapToDtoAsync(collaboration);
    }

    public async Task<IEnumerable<CollaborationRequestDto>> GetMyRequestsAsync(Guid studentId)
    {
        var membershipIds = await _context.ProjectMembers
            .Where(pm => pm.StudentId == studentId)
            .Select(pm => pm.RequestId)
            .ToListAsync();

        var collaborations = await _context.CollaborationRequests
            .Where(c => membershipIds.Contains(c.Id) && c.IsActive)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var dtos = new List<CollaborationRequestDto>();
        foreach (var collaboration in collaborations)
        {
            dtos.Add(await MapToDtoAsync(collaboration));
        }

        return dtos;
    }

    public async Task<IEnumerable<CollaborationRequestDto>> GetOpenRequestsAsync()
    {
        var collaborations = await _context.CollaborationRequests
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var openRequests = new List<CollaborationRequestDto>();
        foreach (var collaboration in collaborations)
        {
            var dto = await MapToDtoAsync(collaboration);
            if (dto.IsOpen)
            {
                openRequests.Add(dto);
            }
        }

        return openRequests;
    }

    public async Task<CollaborationRequestDto> JoinAsync(Guid requestId, Guid studentId)
    {
        var collaboration = await _context.CollaborationRequests.FindAsync(requestId);
        if (collaboration == null)
            throw new InvalidOperationException($"Collaboration request {requestId} not found");

        // Check if student is already a member
        var existingMember = await _context.ProjectMembers
            .FirstOrDefaultAsync(pm => pm.RequestId == requestId && pm.StudentId == studentId);

        if (existingMember != null)
            throw new InvalidOperationException("Student is already a member of this project");

        // Check if project is full
        var currentMembers = await _context.ProjectMembers
            .CountAsync(pm => pm.RequestId == requestId);

        if (currentMembers >= collaboration.NumberOfMembers)
            throw new InvalidOperationException("Project is full");

        var projectMember = new ProjectMember
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            StudentId = studentId,
            JoinedAt = DateTime.UtcNow
        };

        _context.ProjectMembers.Add(projectMember);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Student {StudentId} joined collaboration {CollaborationId}",
            studentId, requestId);

        return await MapToDtoAsync(collaboration);
    }

    public async Task<CollaborationRequestDto> UpdateAsync(Guid id, UpdateCollaborationRequest request)
    {
        var collaboration = await _context.CollaborationRequests.FindAsync(id);
        if (collaboration == null)
            throw new InvalidOperationException($"Collaboration request {id} not found");

        if (!string.IsNullOrEmpty(request.ProjectTitle))
            collaboration.ProjectTitle = request.ProjectTitle;

        if (!string.IsNullOrEmpty(request.Description))
            collaboration.Description = request.Description;

        if (request.RequiredSkills != null)
            collaboration.RequiredSkills = request.RequiredSkills;

        if (request.NumberOfMembers.HasValue)
            collaboration.NumberOfMembers = request.NumberOfMembers.Value;

        if (request.Deadline.HasValue)
            collaboration.Deadline = request.Deadline.Value;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Collaboration request updated: {CollaborationId}", id);

        return await MapToDtoAsync(collaboration);
    }

    public async Task DeleteAsync(Guid id, Guid studentId)
    {
        var collaboration = await _context.CollaborationRequests.FindAsync(id);
        if (collaboration == null)
            throw new InvalidOperationException($"Collaboration request {id} not found");

        // Only creator can delete
        if (collaboration.CreatedBy != studentId)
            throw new InvalidOperationException("Only the creator can delete this request");

        collaboration.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Collaboration request deleted: {CollaborationId}", id);
    }

    public async Task<IEnumerable<StudentMatchDto>> GetSkillMatchedStudentsAsync(List<string> requiredSkills, Guid excludeStudentId)
    {
        if (!requiredSkills.Any())
            return Enumerable.Empty<StudentMatchDto>();

        var studentSkills = await _context.StudentProfiles
            .Where(sp => sp.UserId != excludeStudentId)
            .Include(sp => sp.User)
            .Include(sp => sp.StudentSkills)
            .ThenInclude(ss => ss.Skill)
            .ToListAsync();

        var matches = new List<StudentMatchDto>();

        foreach (var student in studentSkills)
        {
            var studentSkillNames = student.StudentSkills
                .Select(ss => ss.Skill?.Name?.ToLower() ?? string.Empty)
                .ToList();

            var matchingCount = requiredSkills
                .Count(skill => studentSkillNames.Any(s => s.Contains(skill.ToLower())));

            if (matchingCount > 0)
            {
                matches.Add(new StudentMatchDto
                {
                    Id = student.UserId,
                    Name = student.User?.Name ?? "Unknown",
                    Skills = string.Join(", ", student.StudentSkills.Select(ss => ss.Skill?.Name)),
                    MatchingSkillCount = matchingCount
                });
            }
        }

        return matches.OrderByDescending(m => m.MatchingSkillCount).Take(20);
    }

    private async Task<CollaborationRequestDto> MapToDtoAsync(CollaborationRequest collaboration)
    {
        var creator = await _context.Users.FindAsync(collaboration.CreatedBy);
        var memberCount = await _context.ProjectMembers
            .CountAsync(pm => pm.RequestId == collaboration.Id);

        return new CollaborationRequestDto
        {
            Id = collaboration.Id,
            ProjectTitle = collaboration.ProjectTitle,
            Description = collaboration.Description,
            RequiredSkills = collaboration.RequiredSkills,
            NumberOfMembers = collaboration.NumberOfMembers,
            CurrentMembers = memberCount,
            Deadline = collaboration.Deadline,
            CreatorName = creator?.Name ?? "Unknown",
            CreatedAt = collaboration.CreatedAt
        };
    }
}
