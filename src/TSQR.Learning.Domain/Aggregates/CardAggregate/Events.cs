namespace TSQR.Learning.Domain.Aggregates.CardAggregate;

public sealed record CardCreatedDomainEvent(
    CardId CardId,
    DeckId DeckId,
    int CommunityId) : DomainEvent;

public sealed record CardReviewedDomainEvent(
    CardId CardId,
    bool WasCorrect,
    Confidence Confidence,
    int BoxBefore,
    int BoxAfter,
    DateTime NextDueAt,
    int CommunityId) : DomainEvent;
