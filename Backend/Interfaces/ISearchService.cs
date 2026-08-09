namespace VSBians.API.Interfaces;

public interface ISearchService
{
    Task<List<SearchResultDto>> SearchAsync(string query, Guid? studentId = null);
    Task<List<SearchResultDto>> SearchAnnouncementsAsync(string query);
    Task<List<SearchResultDto>> SearchEventsAsync(string query);
    Task<List<SearchResultDto>> SearchAssignmentsAsync(string query, Guid? studentId = null);
}

public class SearchResultDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Announcement, Event, Assignment, etc.
    public DateTime CreatedAt { get; set; }
    public string? RelevanceScore { get; set; }
}
