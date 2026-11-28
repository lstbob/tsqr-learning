using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Learning.Application.Cards;
using TSQR.Learning.WebApi.Controllers.Dtos;
using TSQR.Learning.WebApi.Queries;

namespace TSQR.Learning.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/cards")]
public sealed class CardsController(
    IInteractor<CreateCardCommand, Result<CardId>> createCard,
    IInteractor<RecordReviewCommand, Result<ReviewOutcome>> recordReview,
    IInteractor<RevealCardQuery, Result<RevealResponse>> revealCard
) : LearnerControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCardRequest request)
    {
        var result = await createCard.ExecuteAsync(
            new CreateCardCommand(LearnerSub, CommunityId, request.DeckId, request.Cue, request.ExpectedAnswer));
        if (result.IsFailure)
            return Failure(result.Error);
        return Ok(new { id = result.Value.Value });
    }

    [HttpPost("{id:int}/reveal")]
    public async Task<IActionResult> Reveal(int id, [FromBody] RevealRequest request)
    {
        var result = await revealCard.ExecuteAsync(
            new RevealCardQuery(CommunityId, LearnerSub, id, request.GivenAnswer));
        if (result.IsFailure)
            return Failure(result.Error);
        return Ok(result.Value);
    }

    [HttpPost("{id:int}/reviews")]
    public async Task<IActionResult> RecordReview(int id, [FromBody] RecordReviewRequest request)
    {
        var result = await recordReview.ExecuteAsync(
            new RecordReviewCommand(
                LearnerSub, CommunityId, id, request.GivenAnswer, request.Confidence, request.WasCorrect));
        if (result.IsFailure)
            return Failure(result.Error);
        return Ok(result.Value);
    }
}
