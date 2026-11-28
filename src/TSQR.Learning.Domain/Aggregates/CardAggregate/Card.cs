namespace TSQR.Learning.Domain.Aggregates.CardAggregate;

public sealed class Card : Entity<CardId>, IAggregateRoot
{
    public const int CueMaxLength = 1000;
    public const int AnswerMaxLength = 2000;

    private readonly List<Review> _pendingReviews = [];

    public DeckId DeckId { get; private set; }
    public int CommunityId { get; private set; }
    public Guid OwnerSub { get; private set; }
    public string Cue { get; private set; }
    public string ExpectedAnswer { get; private set; }
    public LeitnerBox Box { get; private set; }
    public DateTime DueAt { get; private set; }
    public int ReviewCount { get; private set; }
    public int LapseCount { get; private set; }
    public DateTime? LastReviewedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyList<Review> PendingReviews => _pendingReviews;

    private Card(
        CardId id,
        DeckId deckId,
        int communityId,
        Guid ownerSub,
        string cue,
        string expectedAnswer,
        LeitnerBox box,
        DateTime dueAt,
        int reviewCount,
        int lapseCount,
        DateTime? lastReviewedAt,
        DateTime createdAt) : base(id)
    {
        DeckId = deckId;
        CommunityId = communityId;
        OwnerSub = ownerSub;
        Cue = cue;
        ExpectedAnswer = expectedAnswer;
        Box = box;
        DueAt = dueAt;
        ReviewCount = reviewCount;
        LapseCount = lapseCount;
        LastReviewedAt = lastReviewedAt;
        CreatedAt = createdAt;
    }

    public static Result<Card> Create(
        DeckId deckId,
        Guid ownerSub,
        int communityId,
        string cue,
        string expectedAnswer,
        DateTime now)
    {
        if (deckId.Value <= 0)
            return new ValidationError(nameof(deckId), "Deck is required.");

        if (ownerSub == Guid.Empty)
            return new ValidationError(nameof(ownerSub), "Owner is required.");

        var communityResult = communityId.ValidatePositive(nameof(communityId));
        if (communityResult.IsFailure)
            return communityResult.Error;

        var cueResult = cue.Validate(nameof(cue));
        if (cueResult.IsFailure)
            return cueResult.Error;

        var trimmedCue = cue.Trim();
        if (trimmedCue.Length > CueMaxLength)
            return new ValidationError(nameof(cue), "Cue must be 1000 characters or fewer.");

        var answerResult = expectedAnswer.Validate(nameof(expectedAnswer));
        if (answerResult.IsFailure)
            return answerResult.Error;

        var trimmedAnswer = expectedAnswer.Trim();
        if (trimmedAnswer.Length > AnswerMaxLength)
            return new ValidationError(nameof(expectedAnswer), "Expected answer must be 2000 characters or fewer.");

        return new Card(
            new CardId(0), deckId, communityId, ownerSub, trimmedCue, trimmedAnswer,
            LeitnerBox.First, now, 0, 0, null, now);
    }

    public static Card Rehydrate(
        CardId id,
        DeckId deckId,
        int communityId,
        Guid ownerSub,
        string cue,
        string expectedAnswer,
        int box,
        DateTime dueAt,
        int reviewCount,
        int lapseCount,
        DateTime? lastReviewedAt,
        DateTime createdAt,
        long rowVersion)
    {
        var card = new Card(
            id, deckId, communityId, ownerSub, cue, expectedAnswer,
            LeitnerBox.Create(box).Value, dueAt, reviewCount, lapseCount, lastReviewedAt, createdAt);
        card.SetRowVersion(rowVersion);
        return card;
    }

    public bool IsOwnedBy(Guid ownerSub, int communityId) =>
        OwnerSub == ownerSub && CommunityId == communityId;

    public Result<Review> RecordReview(
        string givenAnswer,
        Confidence confidence,
        bool wasCorrect,
        DateTime now)
    {
        var answerResult = givenAnswer.Validate(nameof(givenAnswer));
        if (answerResult.IsFailure)
            return answerResult.Error;

        var trimmedAnswer = givenAnswer.Trim();
        if (trimmedAnswer.Length > AnswerMaxLength)
            return new ValidationError(nameof(givenAnswer), "Answer must be 2000 characters or fewer.");

        if (!Enum.IsDefined(confidence))
            return new ValidationError(nameof(confidence), "Confidence must be Low, Medium or High.");

        if (now < DueAt)
            return new DomainError("CardNotDue", "The card is not due yet.");

        var boxBefore = Box.Number;
        Box = wasCorrect ? Box.Promote() : Box.Reset();
        if (!wasCorrect)
            LapseCount++;
        ReviewCount++;
        LastReviewedAt = now;
        DueAt = now + Box.Interval;

        var review = Review.Create(
            Id, CommunityId, OwnerSub, trimmedAnswer, confidence, wasCorrect,
            boxBefore, Box.Number, now);
        _pendingReviews.Add(review);

        AddDomainEvent(new CardReviewedDomainEvent(
            Id, wasCorrect, confidence, boxBefore, Box.Number, DueAt, CommunityId));

        return review;
    }

    internal void ClearPendingReviews() => _pendingReviews.Clear();

    internal void MarkCreated() =>
        AddDomainEvent(new CardCreatedDomainEvent(Id, DeckId, CommunityId));
}
