using VSBians.API.DTOs.AI;

namespace VSBians.API.Interfaces;

public interface IAssistantService
{
    Task<string> AnswerStudentQuestionAsync(Guid studentId, string question);
    Task<DailyPlanDto> GetDailyPlanAsync(Guid studentId);
    Task<UpcomingActivitiesDto> GetUpcomingActivitiesAsync(Guid studentId, int daysAhead = 7);
    Task<PriorityRecommendationDto> GetPriorityRecommendationsAsync(Guid studentId);
}
