using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.DTOs.Placement;
using VSBians.API.Entities;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class PlacementService : IPlacementService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PlacementService> _logger;

    public PlacementService(ApplicationDbContext context, ILogger<PlacementService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PlacementOpportunityDto> CreateAsync(CreatePlacementRequest request, Guid createdBy)
    {
        var placement = new PlacementOpportunity
        {
            Id = Guid.NewGuid(),
            CompanyName = request.CompanyName,
            JobRole = request.JobRole,
            Description = request.Description,
            EligibilityCriteria = request.EligibilityCriteria,
            ApplicationDeadline = request.ApplicationDeadline,
            TestDate = request.TestDate,
            InterviewDate = request.InterviewDate,
            Location = request.Location,
            Package = request.Package?.ToString(),
            CreatedBy = createdBy,
            IsActive = true
        };

        _context.PlacementOpportunities.Add(placement);
        await _context.SaveChangesAsync();

        // Add target tags
        if (request.TargetTagIds.Any())
        {
            var placementTags = request.TargetTagIds.Select(tagId => new PlacementTag
            {
                PlacementId = placement.Id,
                TagId = tagId
            }).ToList();

            _context.PlacementTags.AddRange(placementTags);
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Placement opportunity created: {PlacementId} for {CompanyName}", placement.Id, placement.CompanyName);

        return await MapToDtoAsync(placement);
    }

    public async Task<PlacementOpportunityDto?> GetByIdAsync(Guid id)
    {
        var placement = await _context.PlacementOpportunities
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        return placement == null ? null : await MapToDtoAsync(placement);
    }

    public async Task<IEnumerable<PlacementOpportunityDto>> GetAllAsync()
    {
        var placements = await _context.PlacementOpportunities
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = new List<PlacementOpportunityDto>();
        foreach (var placement in placements)
        {
            dtos.Add(await MapToDtoAsync(placement));
        }

        return dtos;
    }

    public async Task<IEnumerable<PlacementOpportunityDto>> GetForStudentAsync(Guid studentId)
    {
        var studentTags = await _context.StudentTags
            .Where(st => st.StudentId == studentId)
            .Select(st => st.TagId)
            .ToListAsync();

        if (!studentTags.Any())
            return Enumerable.Empty<PlacementOpportunityDto>();

        var placements = await _context.PlacementOpportunities
            .Where(p => p.IsActive)
            .Include(p => p.PlacementTags)
            .ToListAsync();

        var relevantPlacements = new List<PlacementOpportunity>();

        foreach (var placement in placements)
        {
            var placementTagIds = placement.PlacementTags.Select(pt => pt.TagId).ToList();

            // Check if student has all required tags
            if (placementTagIds.Count > 0 && placementTagIds.All(tagId => studentTags.Contains(tagId)))
            {
                relevantPlacements.Add(placement);
            }
        }

        var dtos = new List<PlacementOpportunityDto>();
        foreach (var placement in relevantPlacements.OrderByDescending(p => p.CreatedAt))
        {
            dtos.Add(await MapToDtoAsync(placement));
        }

        return dtos;
    }

    public async Task<IEnumerable<PlacementOpportunityDto>> GetFilteredAsync(string? search, string? skill, DateTime? afterDeadline)
    {
        var query = _context.PlacementOpportunities
            .Where(p => p.IsActive)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var lowerSearch = search.ToLower();
            query = query.Where(p => p.CompanyName.ToLower().Contains(lowerSearch)
                || p.JobRole.ToLower().Contains(lowerSearch)
                || p.Description.ToLower().Contains(lowerSearch));
        }

        if (afterDeadline.HasValue)
        {
            query = query.Where(p => p.ApplicationDeadline >= afterDeadline.Value);
        }

        var placements = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = new List<PlacementOpportunityDto>();
        foreach (var placement in placements)
        {
            dtos.Add(await MapToDtoAsync(placement));
        }

        return dtos;
    }

    public async Task<PlacementOpportunityDto> UpdateAsync(Guid id, UpdatePlacementRequest request)
    {
        var placement = await _context.PlacementOpportunities.FindAsync(id);
        if (placement == null)
            throw new InvalidOperationException($"Placement opportunity {id} not found");

        if (!string.IsNullOrEmpty(request.CompanyName))
            placement.CompanyName = request.CompanyName;

        if (!string.IsNullOrEmpty(request.JobRole))
            placement.JobRole = request.JobRole;

        if (!string.IsNullOrEmpty(request.Description))
            placement.Description = request.Description;

        if (request.EligibilityCriteria != null)
            placement.EligibilityCriteria = request.EligibilityCriteria;

        if (request.ApplicationDeadline.HasValue)
            placement.ApplicationDeadline = request.ApplicationDeadline.Value;

        if (request.TestDate.HasValue)
            placement.TestDate = request.TestDate.Value;

        if (request.InterviewDate.HasValue)
            placement.InterviewDate = request.InterviewDate.Value;

        if (request.Location != null)
            placement.Location = request.Location;

        if (request.Package.HasValue)
            placement.Package = request.Package.Value.ToString();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Placement opportunity updated: {PlacementId}", id);

        return await MapToDtoAsync(placement);
    }

    public async Task DeleteAsync(Guid id)
    {
        var placement = await _context.PlacementOpportunities.FindAsync(id);
        if (placement == null)
            throw new InvalidOperationException($"Placement opportunity {id} not found");

        placement.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Placement opportunity deleted: {PlacementId}", id);
    }

    private async Task<PlacementOpportunityDto> MapToDtoAsync(PlacementOpportunity placement)
    {
        var tags = await _context.PlacementTags
            .Where(pt => pt.PlacementId == placement.Id)
            .Include(pt => pt.Tag)
            .Select(pt => pt.Tag.Name)
            .ToListAsync();

        return new PlacementOpportunityDto
        {
            Id = placement.Id,
            CompanyName = placement.CompanyName,
            JobRole = placement.JobRole,
            Description = placement.Description,
            EligibilityCriteria = placement.EligibilityCriteria,
            ApplicationDeadline = placement.ApplicationDeadline ?? DateTime.UtcNow,
            TestDate = placement.TestDate,
            InterviewDate = placement.InterviewDate,
            Location = placement.Location,
            Package = placement.Package,
            TargetTags = tags,
            CreatedAt = placement.CreatedAt,
            IsActive = placement.IsActive
        };
    }
}
