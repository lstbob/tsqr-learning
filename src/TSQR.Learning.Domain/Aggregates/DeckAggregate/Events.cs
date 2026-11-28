namespace TSQR.Learning.Domain.Aggregates.DeckAggregate;

public sealed record DeckCreatedDomainEvent(
    DeckId DeckId,
    Guid OwnerSub,
    int CommunityId) : DomainEvent;
