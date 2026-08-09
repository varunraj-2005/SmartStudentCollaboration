using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.Interfaces;

namespace VSBians.API.Services;

public class SearchService : ISearchService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SearchService> _logger;

    public SearchService(ApplicationDbContext context, ILogger<SearchService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<SearchResultDto>> SearchAsync(string query, Guid? studentId = null)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return new List<SearchResultDto>();

        var lowerQuery = query.ToLower();
        var results = new List<SearchResultDto>();

        // Search announcements
        var announcements = await _context.Announcements
            .Where(a => a.IsActive && (a.Title.ToLower().Contains(lowerQuery) || a.Message.ToLower().Contains(lowerQuery)))
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .Select(a => new SearchResultDto
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Message,
                Type = "Announcement",
                CreatedAt = a.CreatedAt,
                RelevanceScore = "High"
            })
            .ToListAsync();

        results.AddRange(announcements);

        // Search events
        var events = await _context.Events
            .Where(e => e.IsActive && (e.Title.ToLower().Contains(lowerQuery) || e.Description.ToLower().Contains(lowerQuery)))
            .OrderByDescending(e => e.StartDateTime)
            .Take(10)
            .Select(e => new SearchResultDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                Type = "Event",
                CreatedAt = e.CreatedAt,
                RelevanceScore = "High"
            })
            .ToListAsync();

        results.AddRange(events);

        // Search assignments
        var assignments = await _context.Assignments
            .Where(a => a.IsActive && (a.Title.ToLower().Contains(lowerQuery) || a.Description.ToLower().Contains(lowerQuery)))
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .Select(a => new SearchResultDto
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Description,
                Type = "Assignment",
                CreatedAt = a.CreatedAt,
                RelevanceScore = "Medium"
            })
            .ToListAsync();

        results.AddRange(assignments);

        _logger.LogInformation("Search executed for query: {Query}, found {Count} results", query, results.Count);
        return results.OrderByDescending(r => r.CreatedAt).ToList();
    }

    public async Task<List<SearchResultDto>> SearchAnnouncementsAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<SearchResultDto>();

        var lowerQuery = query.ToLower();

        return await _context.Announcements
            .Where(a => a.IsActive && (a.Title.ToLower().Contains(lowerQuery) || a.Message.ToLower().Contains(lowerQuery)))
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new SearchResultDto
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Message,
                Type = "Announcement",
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<List<SearchResultDto>> SearchEventsAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<SearchResultDto>();

        var lowerQuery = query.ToLower();

        return await _context.Events
            .Where(e => e.IsActive && (e.Title.ToLower().Contains(lowerQuery) || e.Description.ToLower().Contains(lowerQuery)))
            .OrderByDescending(e => e.StartDateTime)
            .Select(e => new SearchResultDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                Type = "Event",
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<List<SearchResultDto>> SearchAssignmentsAsync(string query, Guid? studentId = null)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<SearchResultDto>();

        var lowerQuery = query.ToLower();

        return await _context.Assignments
            .Where(a => a.IsActive && (a.Title.ToLower().Contains(lowerQuery) || a.Description.ToLower().Contains(lowerQuery)))
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new SearchResultDto
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Description,
                Type = "Assignment",
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();
    }
}
