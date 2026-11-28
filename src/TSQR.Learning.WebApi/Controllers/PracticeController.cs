using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Learning.WebApi.Controllers.Dtos;
using TSQR.Learning.WebApi.Queries;

namespace TSQR.Learning.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/practice")]
public sealed class PracticeController(
    IInteractor<GetPracticeQueueQuery, List<PracticeCard>> getQueue
) : LearnerControllerBase
{
    [HttpGet("queue")]
    public async Task<List<PracticeCard>> GetQueue([FromQuery] int limit = 20)
    {
        return await getQueue.ExecuteAsync(
            new GetPracticeQueueQuery(CommunityId, LearnerSub, limit));
    }
}
