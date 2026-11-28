namespace TSQR.Learning.Domain.Aggregates.DeckAggregate;

public sealed class Deck : Entity<DeckId>, IAggregateRoot
{
    public const int NameMaxLength = 200;

    public int CommunityId { get; private set; }
    public Guid OwnerSub { get; private set; }
    public string Name { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Deck(
        DeckId id,
        int communityId,
        Guid ownerSub,
        string name,
        DateTime createdAt) : base(id)
    {
        CommunityId = communityId;
        OwnerSub = ownerSub;
        Name = name;
        CreatedAt = createdAt;
    }

    public static Result<Deck> Create(Guid ownerSub, int communityId, string name, DateTime now)
    {
        if (ownerSub == Guid.Empty)
            return new ValidationError(nameof(ownerSub), "Owner is required.");

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        var nameResult = name.Validate(nameof(name));
        if (nameResult.IsFailure)
            return nameResult.Error;

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
            return new ValidationError(nameof(name), "Name must be 200 characters or fewer.");

        return new Deck(new DeckId(0), communityId, ownerSub, trimmed, now);
    }

    public static Deck Rehydrate(
        DeckId id,
        int communityId,
        Guid ownerSub,
        string name,
        DateTime createdAt,
        long rowVersion)
    {
        var deck = new Deck(id, communityId, ownerSub, name, createdAt);
        deck.SetRowVersion(rowVersion);
        return deck;
    }

    public bool IsOwnedBy(Guid ownerSub, int communityId) =>
        OwnerSub == ownerSub && CommunityId == communityId;

    internal void MarkCreated() =>
        AddDomainEvent(new DeckCreatedDomainEvent(Id, OwnerSub, CommunityId));
}
