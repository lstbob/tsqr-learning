namespace TSQR.Learning.Application.Decks;

public record CreateDeckCommand(Guid OwnerSub, int CommunityId, string Name);

public sealed class CreateDeckCommandHandler(
    IRepository<Deck, DeckId> deckRepository,
    IDomainEventDispatcher dispatcher,
    TimeProvider timeProvider) : IInteractor<CreateDeckCommand, Result<DeckId>>
{
    public async Task<Result<DeckId>> ExecuteAsync(CreateDeckCommand request, CancellationToken ct = default)
    {
        var createResult = Deck.Create(
            request.OwnerSub,
            request.CommunityId,
            request.Name,
            timeProvider.GetUtcNow().UtcDateTime);
        if (createResult.IsFailure)
            return createResult.Error;

        var deck = createResult.Value;
        await deckRepository.AddAsync(deck, ct);
        await deckRepository.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(deck, dispatcher, ct);
        return deck.Id;
    }
}
