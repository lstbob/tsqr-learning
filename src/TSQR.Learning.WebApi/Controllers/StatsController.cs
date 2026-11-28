using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Learning.WebApi.Controllers.Dtos;
using TSQR.Learning.WebApi.Queries;

namespace TSQR.Learning.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/stats")]
public sealed class StatsController(
    IInteractor<GetLearningStatsQuery, LearningStats> getStats
) : LearnerControllerBase
{
    [HttpGet]
    public async Task<LearningStats> GetStats()
    {
        return await getStats.ExecuteAsync(new GetLearningStatsQuery(CommunityId, LearnerSub));
    }
}
