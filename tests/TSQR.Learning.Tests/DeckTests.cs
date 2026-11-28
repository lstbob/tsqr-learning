using TSQR.Common.Errors;
using TSQR.Learning.Domain.Aggregates.DeckAggregate;

namespace TSQR.Learning.Tests;

public class DeckTests
{
    private static readonly DateTime Now = new(2027, 3, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.NewGuid();

    [Fact]
    public void Create_ValidInput_TrimsNameAndSetsFields()
    {
        var result = Deck.Create(Owner, 4, "  Spanish verbs  ", Now);

        Assert.True(result.IsSuccess);
        var deck = result.Value;
        Assert.Equal("Spanish verbs", deck.Name);
        Assert.Equal(4, deck.CommunityId);
        Assert.Equal(Owner, deck.OwnerSub);
        Assert.Equal(Now, deck.CreatedAt);
        Assert.Equal(0, deck.Id.Value);
    }

    [Fact]
    public void Create_EmptyOwner_ReturnsValidationError()
    {
        var result = Deck.Create(Guid.Empty, 4, "Deck", Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_ReturnsValidationError(string name)
    {
        var result = Deck.Create(Owner, 4, name, Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_NameOver200Characters_ReturnsValidationError()
    {
        var result = Deck.Create(Owner, 4, new string('a', 201), Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Name must be 200 characters or fewer.", result.Error.Message);
    }

    [Fact]
    public void Create_NameOf200Characters_Succeeds()
    {
        Assert.True(Deck.Create(Owner, 4, new string('a', 200), Now).IsSuccess);
    }

    [Fact]
    public void Create_CommunityZero_ReturnsValidationError()
    {
        var result = Deck.Create(Owner, 0, "Deck", Now);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void IsOwnedBy_MatchesOwnerAndCommunity()
    {
        var deck = Deck.Create(Owner, 4, "Deck", Now).Value;

        Assert.True(deck.IsOwnedBy(Owner, 4));
        Assert.False(deck.IsOwnedBy(Guid.NewGuid(), 4));
        Assert.False(deck.IsOwnedBy(Owner, 5));
    }

    [Fact]
    public void Rehydrate_RestoresStateAndRowVersion()
    {
        var deck = Deck.Create(Owner, 4, "Deck", Now).Value;
        var restored = Deck.Rehydrate(new DeckId(7), 4, Owner, "Deck", Now, 99);

        Assert.Equal(7, restored.Id.Value);
        Assert.Equal(99, restored.RowVersion);
        Assert.Equal(deck.Name, restored.Name);
    }
}
