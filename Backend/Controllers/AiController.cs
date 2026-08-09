using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VSBians.API.DTOs.AI;
using VSBians.API.DTOs.Common;
using VSBians.API.Interfaces;

namespace VSBians.API.Controllers;

/// <summary>
/// AI Assistant endpoints for students.
/// Provides personalized recommendations, daily plans, and answers to questions.
/// </summary>
[ApiController]
[Route("api/ai")]
[Tags("AI Assistant")]
[Authorize(Policy = "StudentOnly")]
[Produces("application/json")]
public class AiController : ControllerBase
{
    private readonly IAssistantService _assistant;
    private readonly ILogger<AiController> _logger;

    public AiController(IAssistantService assistant, ILogger<AiController> logger)
    {
        _assistant = assistant;
        _logger = logger;
    }

    /// <summary>
    /// Ask the AI assistant a question.
    /// The assistant uses student context (profile, skills, tasks, assignments) to provide personalized answers.
    /// </summary>
    [HttpPost("ask")]
    [ProducesResponseType(typeof(ApiResponse<AiAnswerResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> AskQuestion([FromBody] AiQuestionRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<object>.Fail("Validation failed", 400, errors));
            }

            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest(ApiResponse<object>.Fail("Question cannot be empty"));

            var studentId = GetCurrentStudentId();
            var answer = await _assistant.AnswerStudentQuestionAsync(studentId, request.Question);

            var response = new AiAnswerResponse
            {
                Answer = answer,
                GeneratedAt = DateTime.UtcNow
            };

            _logger.LogInformation("AI question answered for student {StudentId}", studentId);
            return Ok(ApiResponse<AiAnswerResponse>.Ok(response, "Answer generated"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error answering AI question for student {StudentId}", GetCurrentStudentId());
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to generate answer"));
        }
    }

    /// <summary>
    /// Get a personalized daily plan for the current student.
    /// Prioritizes tasks, assignments, events, and deadlines for the day.
    /// </summary>
    [HttpGet("daily-plan")]
    [ProducesResponseType(typeof(ApiResponse<DailyPlanDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetDailyPlan()
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var dailyPlan = await _assistant.GetDailyPlanAsync(studentId);

            _logger.LogInformation("Daily plan retrieved for student {StudentId}", studentId);
            return Ok(ApiResponse<DailyPlanDto>.Ok(dailyPlan, "Daily plan generated"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving daily plan for student {StudentId}", GetCurrentStudentId());
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to generate daily plan"));
        }
    }

    /// <summary>
    /// Get upcoming activities (assignments, events, deadlines) for the student.
    /// Includes a lookahead window (default 7 days).
    /// </summary>
    [HttpGet("upcoming-activities")]
    [ProducesResponseType(typeof(ApiResponse<UpcomingActivitiesDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetUpcomingActivities([FromQuery] int daysAhead = 7)
    {
        try
        {
            if (daysAhead < 1 || daysAhead > 365)
                return BadRequest(ApiResponse<object>.Fail("Days ahead must be between 1 and 365"));

            var studentId = GetCurrentStudentId();
            var activities = await _assistant.GetUpcomingActivitiesAsync(studentId, daysAhead);

            _logger.LogInformation("Upcoming activities retrieved for student {StudentId}", studentId);
            return Ok(ApiResponse<UpcomingActivitiesDto>.Ok(activities, "Upcoming activities retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving upcoming activities for student {StudentId}", GetCurrentStudentId());
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to retrieve upcoming activities"));
        }
    }

    /// <summary>
    /// Get priority recommendations for the student.
    /// Analyzes tasks, deadlines, and skills to suggest what to focus on.
    /// </summary>
    [HttpGet("priority-recommendations")]
    [ProducesResponseType(typeof(ApiResponse<PriorityRecommendationDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> GetPriorityRecommendations()
    {
        try
        {
            var studentId = GetCurrentStudentId();
            var recommendations = await _assistant.GetPriorityRecommendationsAsync(studentId);

            _logger.LogInformation("Priority recommendations retrieved for student {StudentId}", studentId);
            return Ok(ApiResponse<PriorityRecommendationDto>.Ok(recommendations, "Recommendations generated"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving priority recommendations for student {StudentId}", GetCurrentStudentId());
            return StatusCode(500, ApiResponse<object>.ServerError("Failed to generate recommendations"));
        }
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Extracts the current student ID from JWT claims.</summary>
    private Guid GetCurrentStudentId()
    {
        var claim = User.FindFirstValue("userId")
                 ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(claim, out var id))
            throw new UnauthorizedAccessException("Invalid user ID in token");

        return id;
    }
}
