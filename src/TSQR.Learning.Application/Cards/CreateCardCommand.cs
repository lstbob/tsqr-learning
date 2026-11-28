namespace TSQR.Learning.Application.Cards;

public record CreateCardCommand(
    Guid OwnerSub,
    int CommunityId,
    int DeckId,
    string Cue,
    string ExpectedAnswer);

public sealed class CreateCardCommandHandler(
    IRepository<Deck, DeckId> deckRepository,
    IRepository<Card, CardId> cardRepository,
    IDomainEventDispatcher dispatcher,
    TimeProvider timeProvider) : IInteractor<CreateCardCommand, Result<CardId>>
{
    public async Task<Result<CardId>> ExecuteAsync(CreateCardCommand request, CancellationToken ct = default)
    {
        var deck = await deckRepository.GetByIdAsync(new DeckId(request.DeckId), ct);
        if (deck is null || !deck.IsOwnedBy(request.OwnerSub, request.CommunityId))
            return new NotFoundError("DeckNotFound", "Deck not found.");

        var createResult = Card.Create(
            deck.Id,
            request.OwnerSub,
            request.CommunityId,
            request.Cue,
            request.ExpectedAnswer,
            timeProvider.GetUtcNow().UtcDateTime);
        if (createResult.IsFailure)
            return createResult.Error;

        var card = createResult.Value;
        await cardRepository.AddAsync(card, ct);
        await cardRepository.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(card, dispatcher, ct);
        return card.Id;
    }
}
