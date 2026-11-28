using TSQR.Common.Errors;
using TSQR.Learning.Domain.Aggregates.CardAggregate;
using TSQR.Learning.Domain.Aggregates.DeckAggregate;

namespace TSQR.Learning.Tests;

public class CardTests
{
    private static readonly DateTime Now = new(2027, 3, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.NewGuid();

    private static Card NewCard() =>
        Card.Create(new DeckId(3), Owner, 4, "Capital of France", "Paris", Now).Value;

    private static Card CardInBox(int box, DateTime dueAt) =>
        Card.Rehydrate(new CardId(1), new DeckId(3), 4, Owner, "Cue", "Answer", box, dueAt, 5, 1, Now, Now, 1);

    [Fact]
    public void Create_ValidInput_StartsInBoxOneDueNow()
    {
        var result = Card.Create(new DeckId(3), Owner, 4, "  Cue  ", "  Answer  ", Now);

        Assert.True(result.IsSuccess);
        var card = result.Value;
        Assert.Equal("Cue", card.Cue);
        Assert.Equal("Answer", card.ExpectedAnswer);
        Assert.Equal(1, card.Box.Number);
        Assert.Equal(Now, card.DueAt);
        Assert.Equal(0, card.ReviewCount);
        Assert.Equal(0, card.LapseCount);
        Assert.Null(card.LastReviewedAt);
        Assert.Equal(Now, card.CreatedAt);
    }

    [Fact]
    public void Create_MissingDeck_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(0), Owner, 4, "Cue", "Answer", Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Deck is required.", result.Error.Message);
    }

    [Fact]
    public void Create_EmptyOwner_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Guid.Empty, 4, "Cue", "Answer", Now);

        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_CommunityZero_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Owner, 0, "Cue", "Answer", Now);

        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_BlankCue_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Owner, 4, " ", "Answer", Now);

        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_CueOver1000Characters_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Owner, 4, new string('a', 1001), "Answer", Now);

        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Cue must be 1000 characters or fewer.", result.Error.Message);
    }

    [Fact]
    public void Create_BlankExpectedAnswer_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Owner, 4, "Cue", "", Now);

        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_ExpectedAnswerOver2000Characters_ReturnsValidationError()
    {
        var result = Card.Create(new DeckId(3), Owner, 4, "Cue", new string('a', 2001), Now);

        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Expected answer must be 2000 characters or fewer.", result.Error.Message);
    }

    [Fact]
    public void RecordReview_Correct_PromotesBoxAndSchedulesNextDue()
    {
        var card = NewCard();

        var result = card.RecordReview("Paris", Confidence.High, true, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, card.Box.Number);
        Assert.Equal(Now.AddDays(2), card.DueAt);
        Assert.Equal(1, card.ReviewCount);
        Assert.Equal(0, card.LapseCount);
        Assert.Equal(Now, card.LastReviewedAt);
    }

    [Fact]
    public void RecordReview_WrongFromBoxThree_ResetsToBoxOneAndCountsLapse()
    {
        var card = CardInBox(3, Now);

        var result = card.RecordReview("Lyon", Confidence.Medium, false, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, card.Box.Number);
        Assert.Equal(2, card.LapseCount);
        Assert.Equal(6, card.ReviewCount);
        Assert.Equal(Now.AddDays(1), card.DueAt);
    }

    [Fact]
    public void RecordReview_BlankAnswer_ReturnsValidationErrorAndKeepsState()
    {
        var card = NewCard();

        var result = card.RecordReview("  ", Confidence.High, true, Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(1, card.Box.Number);
        Assert.Equal(0, card.ReviewCount);
        Assert.Equal(Now, card.DueAt);
        Assert.Empty(card.PendingReviews);
        Assert.Empty(card.DomainEvents);
    }

    [Fact]
    public void RecordReview_AnswerOver2000Characters_ReturnsValidationError()
    {
        var card = NewCard();

        var result = card.RecordReview(new string('a', 2001), Confidence.High, true, Now);

        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(0, card.ReviewCount);
    }

    [Fact]
    public void RecordReview_NotDue_ReturnsDomainErrorAndKeepsState()
    {
        var card = CardInBox(2, Now.AddDays(1));

        var result = card.RecordReview("Paris", Confidence.High, true, Now);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<DomainError>(result.Error);
        Assert.Equal("CardNotDue", error.Code);
        Assert.Equal(2, card.Box.Number);
        Assert.Empty(card.PendingReviews);
    }

    [Fact]
    public void RecordReview_UndefinedConfidence_ReturnsValidationError()
    {
        var card = NewCard();

        var result = card.RecordReview("Paris", (Confidence)9, true, Now);

        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Confidence must be Low, Medium or High.", result.Error.Message);
        Assert.Equal(0, card.ReviewCount);
    }

    [Fact]
    public void RecordReview_AddsPendingReviewWithBoxTransition()
    {
        var card = CardInBox(3, Now);

        var result = card.RecordReview("  Paris  ", Confidence.Low, true, Now);

        var review = Assert.Single(card.PendingReviews);
        Assert.Same(result.Value, review);
        Assert.Equal("Paris", review.GivenAnswer);
        Assert.Equal(3, review.BoxBefore);
        Assert.Equal(4, review.BoxAfter);
        Assert.Equal(Confidence.Low, review.Confidence);
        Assert.True(review.WasCorrect);
        Assert.Equal(Now, review.ReviewedAt);
        Assert.Equal(Owner, review.OwnerSub);
        Assert.Equal(4, review.CommunityId);
    }

    [Fact]
    public void RecordReview_RaisesCardReviewedDomainEvent()
    {
        var card = CardInBox(3, Now);

        card.RecordReview("Paris", Confidence.High, true, Now);

        var raised = Assert.IsType<CardReviewedDomainEvent>(Assert.Single(card.DomainEvents));
        Assert.True(raised.WasCorrect);
        Assert.Equal(Confidence.High, raised.Confidence);
        Assert.Equal(3, raised.BoxBefore);
        Assert.Equal(4, raised.BoxAfter);
        Assert.Equal(Now.AddDays(8), raised.NextDueAt);
        Assert.Equal(4, raised.CommunityId);
    }

    [Fact]
    public void ClearPendingReviews_EmptiesList()
    {
        var card = NewCard();
        card.RecordReview("Paris", Confidence.High, true, Now);

        card.ClearPendingReviews();

        Assert.Empty(card.PendingReviews);
    }

    [Fact]
    public void IsOwnedBy_MatchesOwnerAndCommunity()
    {
        var card = NewCard();

        Assert.True(card.IsOwnedBy(Owner, 4));
        Assert.False(card.IsOwnedBy(Guid.NewGuid(), 4));
        Assert.False(card.IsOwnedBy(Owner, 5));
    }
}
