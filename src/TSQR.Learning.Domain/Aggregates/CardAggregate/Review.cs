namespace TSQR.Learning.Domain.Aggregates.CardAggregate;

public sealed class Review : Entity<ReviewId>
{
    public CardId CardId { get; private set; }
    public int CommunityId { get; private set; }
    public Guid OwnerSub { get; private set; }
    public string GivenAnswer { get; private set; }
    public Confidence Confidence { get; private set; }
    public bool WasCorrect { get; private set; }
    public int BoxBefore { get; private set; }
    public int BoxAfter { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    private Review(
        ReviewId id,
        CardId cardId,
        int communityId,
        Guid ownerSub,
        string givenAnswer,
        Confidence confidence,
        bool wasCorrect,
        int boxBefore,
        int boxAfter,
        DateTime reviewedAt) : base(id)
    {
        CardId = cardId;
        CommunityId = communityId;
        OwnerSub = ownerSub;
        GivenAnswer = givenAnswer;
        Confidence = confidence;
        WasCorrect = wasCorrect;
        BoxBefore = boxBefore;
        BoxAfter = boxAfter;
        ReviewedAt = reviewedAt;
    }

    internal static Review Create(
        CardId cardId,
        int communityId,
        Guid ownerSub,
        string givenAnswer,
        Confidence confidence,
        bool wasCorrect,
        int boxBefore,
        int boxAfter,
        DateTime reviewedAt) =>
        new(new ReviewId(0), cardId, communityId, ownerSub, givenAnswer, confidence,
            wasCorrect, boxBefore, boxAfter, reviewedAt);
}
