using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VSBians.API.Interfaces;
using VSBians.API.DTOs.Common;

namespace VSBians.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("Search")]
public class SearchController : ControllerBase
{
    private readonly ISearchService _searchService;

    public SearchController(ISearchService searchService)
    {
        _searchService = searchService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<ISearchService>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Search([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Query must be at least 2 characters" });

        var results = await _searchService.SearchAsync(query);
        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Found {results.Count} results",
            Data = results.Cast<object>().ToList()
        });
    }

    [HttpGet("announcements")]
    [ProducesResponseType(typeof(ApiResponse<List<ISearchService>>), 200)]
    public async Task<IActionResult> SearchAnnouncements([FromQuery] string query)
    {
        var results = await _searchService.SearchAnnouncementsAsync(query);
        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Found {results.Count} announcements",
            Data = results.Cast<object>().ToList()
        });
    }

    [HttpGet("events")]
    [ProducesResponseType(typeof(ApiResponse<List<ISearchService>>), 200)]
    public async Task<IActionResult> SearchEvents([FromQuery] string query)
    {
        var results = await _searchService.SearchEventsAsync(query);
        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Found {results.Count} events",
            Data = results.Cast<object>().ToList()
        });
    }

    [HttpGet("assignments")]
    [ProducesResponseType(typeof(ApiResponse<List<ISearchService>>), 200)]
    public async Task<IActionResult> SearchAssignments([FromQuery] string query)
    {
        var results = await _searchService.SearchAssignmentsAsync(query);
        return Ok(new ApiResponse<List<object>>
        {
            Success = true,
            Message = $"Found {results.Count} assignments",
            Data = results.Cast<object>().ToList()
        });
    }
}
