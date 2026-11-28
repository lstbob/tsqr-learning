namespace TSQR.Learning.Application.Cards;

public record RecordReviewCommand(
    Guid OwnerSub,
    int CommunityId,
    int CardId,
    string GivenAnswer,
    int Confidence,
    bool WasCorrect);

public sealed record ReviewOutcome(int Box, DateTime DueAt);

public sealed class RecordReviewCommandHandler(
    IRepository<Card, CardId> cardRepository,
    IDomainEventDispatcher dispatcher,
    TimeProvider timeProvider) : IInteractor<RecordReviewCommand, Result<ReviewOutcome>>
{
    public async Task<Result<ReviewOutcome>> ExecuteAsync(RecordReviewCommand request, CancellationToken ct = default)
    {
        var card = await cardRepository.GetByIdAsync(new CardId(request.CardId), ct);
        if (card is null || !card.IsOwnedBy(request.OwnerSub, request.CommunityId))
            return new NotFoundError("CardNotFound", "Card not found.");

        var reviewResult = card.RecordReview(
            request.GivenAnswer,
            (Confidence)request.Confidence,
            request.WasCorrect,
            timeProvider.GetUtcNow().UtcDateTime);
        if (reviewResult.IsFailure)
            return reviewResult.Error;

        cardRepository.Update(card);
        await cardRepository.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(card, dispatcher, ct);
        return new ReviewOutcome(card.Box.Number, card.DueAt);
    }
}
