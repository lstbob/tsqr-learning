using System.Net;
using System.Net.Http.Json;
using Dapper;
using TSQR.Learning.Application.Cards;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.IntegrationTests;

[Collection(LearningCollection.Name)]
public sealed class CardEndpointsTests(PostgresFixture fixture)
{
    private sealed record CardRow(int CommunityId, Guid OwnerSub, int ReviewCount);

    private sealed record ReviewRow(int BoxBefore, int BoxAfter, int Confidence, bool WasCorrect);

    [Fact]
    public async Task CreateCard_PersistsRow_InBoxOne()
    {
        var learner = Learner.New();
        using var client = fixture.CreateClient(learner);
        var deckId = await client.CreateDeckAsync();

        var response = await client.PostAsJsonAsync(
            "api/cards", new CreateCardRequest(deckId, "hola", "hello"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreatedResponse>();
        Assert.NotNull(created);

        var cards = await client.GetFromJsonAsync<PagedResult<CardListItem>>($"api/decks/{deckId}/cards");
        Assert.NotNull(cards);
        var card = Assert.Single(cards.Items);
        Assert.Equal(created.Id, card.Id);
        Assert.Equal("hola", card.Cue);
        Assert.Equal("hello", card.ExpectedAnswer);
        Assert.Equal(1, card.Box);
        Assert.Equal(0, card.ReviewCount);

        await using var connection = await fixture.OpenConnectionAsync();
        var row = await connection.QuerySingleAsync<CardRow>(
            "SELECT CommunityId, OwnerSub, ReviewCount FROM Cards WHERE Id = @Id",
            new { created.Id });
        Assert.Equal(learner.CommunityId, row.CommunityId);
        Assert.Equal(learner.Sub, row.OwnerSub);
    }

    [Fact]
    public async Task GetDeckCards_ReturnsPagedResult()
    {
        using var client = fixture.CreateClient(Learner.New());
        var deckId = await client.CreateDeckAsync();
        var first = await client.CreateCardAsync(deckId, "one", "1");
        var second = await client.CreateCardAsync(deckId, "two", "2");
        var third = await client.CreateCardAsync(deckId, "three", "3");

        var page1 = await client.GetFromJsonAsync<PagedResult<CardListItem>>(
            $"api/decks/{deckId}/cards?page=1&pageSize=2");
        var page2 = await client.GetFromJsonAsync<PagedResult<CardListItem>>(
            $"api/decks/{deckId}/cards?page=2&pageSize=2");

        Assert.NotNull(page1);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal([first, second], page1.Items.Select(c => c.Id).ToArray());
        Assert.NotNull(page2);
        Assert.Equal(3, page2.TotalCount);
        Assert.Equal([third], page2.Items.Select(c => c.Id).ToArray());
    }

    [Fact]
    public async Task GetDeckCards_ForUnknownDeck_Returns404()
    {
        using var client = fixture.CreateClient(Learner.New());

        var response = await client.GetAsync("api/decks/2000000000/cards");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RecordReview_Correct_PromotesBoxAndStoresReview()
    {
        using var client = fixture.CreateClient(Learner.New());
        var deckId = await client.CreateDeckAsync();
        var cardId = await client.CreateCardAsync(deckId);

        var response = await client.PostAsJsonAsync(
            $"api/cards/{cardId}/reviews", new RecordReviewRequest("hello", 3, true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var outcome = await response.Content.ReadFromJsonAsync<ReviewOutcome>();
        Assert.NotNull(outcome);
        Assert.Equal(2, outcome.Box);

        await using var connection = await fixture.OpenConnectionAsync();
        var reviews = (await connection.QueryAsync<ReviewRow>(
            "SELECT BoxBefore, BoxAfter, Confidence, WasCorrect FROM Reviews WHERE CardId = @CardId",
            new { CardId = cardId })).ToList();
        var review = Assert.Single(reviews);
        Assert.Equal(1, review.BoxBefore);
        Assert.Equal(2, review.BoxAfter);
        Assert.Equal(3, review.Confidence);
        Assert.True(review.WasCorrect);

        var card = await connection.QuerySingleAsync<CardRow>(
            "SELECT CommunityId, OwnerSub, ReviewCount FROM Cards WHERE Id = @Id",
            new { Id = cardId });
        Assert.Equal(1, card.ReviewCount);
    }
}
