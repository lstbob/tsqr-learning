using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Learning.Application.Decks;
using TSQR.Learning.WebApi.Controllers.Dtos;
using TSQR.Learning.WebApi.Queries;

namespace TSQR.Learning.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/decks")]
public sealed class DecksController(
    IInteractor<GetDecksQuery, PagedResult<DeckListItem>> getDecks,
    IInteractor<GetDeckByIdQuery, DeckListItem?> getDeckById,
    IInteractor<GetDeckCardsQuery, PagedResult<CardListItem>?> getDeckCards,
    IInteractor<CreateDeckCommand, Result<DeckId>> createDeck
) : LearnerControllerBase
{
    [HttpGet]
    public async Task<PagedResult<DeckListItem>> GetDecks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getDecks.ExecuteAsync(
            new GetDecksQuery(CommunityId, LearnerSub, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeckListItem>> GetDeck(int id)
    {
        var result = await getDeckById.ExecuteAsync(
            new GetDeckByIdQuery(CommunityId, LearnerSub, id));
        if (result is null) return NotFound();
        return result;
    }

    [HttpGet("{id:int}/cards")]
    public async Task<ActionResult<PagedResult<CardListItem>>> GetCards(
        int id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await getDeckCards.ExecuteAsync(
            new GetDeckCardsQuery(CommunityId, LearnerSub, id, page, pageSize));
        if (result is null) return NotFound();
        return result;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDeckRequest request)
    {
        var result = await createDeck.ExecuteAsync(
            new CreateDeckCommand(LearnerSub, CommunityId, request.Name));
        if (result.IsFailure)
            return Failure(result.Error);
        return Ok(new { id = result.Value.Value });
    }
}
