using System.Net;
using System.Net.Http.Json;
using Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.IntegrationTests;

[Collection(LearningCollection.Name)]
public sealed class DeckEndpointsTests(PostgresFixture fixture)
{
    private sealed record DeckRow(int CommunityId, Guid OwnerSub, string Name);

    [Fact]
    public async Task CreateDeck_PersistsRow()
    {
        var learner = Learner.New();
        using var client = fixture.CreateClient(learner);

        var response = await client.PostAsJsonAsync("api/decks", new CreateDeckRequest("Spanish verbs"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreatedResponse>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);

        await using var connection = await fixture.OpenConnectionAsync();
        var rows = (await connection.QueryAsync<DeckRow>(
            "SELECT CommunityId, OwnerSub, Name FROM Decks WHERE Id = @Id",
            new { created.Id })).ToList();
        var row = Assert.Single(rows);
        Assert.Equal(learner.CommunityId, row.CommunityId);
        Assert.Equal(learner.Sub, row.OwnerSub);
        Assert.Equal("Spanish verbs", row.Name);
    }

    [Fact]
    public async Task GetDecks_ReturnsPagedResult()
    {
        using var client = fixture.CreateClient(Learner.New());
        var first = await client.CreateDeckAsync("one");
        var second = await client.CreateDeckAsync("two");
        var third = await client.CreateDeckAsync("three");

        var page1 = await client.GetFromJsonAsync<PagedResult<DeckListItem>>("api/decks?page=1&pageSize=2");
        var page2 = await client.GetFromJsonAsync<PagedResult<DeckListItem>>("api/decks?page=2&pageSize=2");

        Assert.NotNull(page1);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(1, page1.Page);
        Assert.Equal(2, page1.PageSize);
        Assert.Equal([third, second], page1.Items.Select(d => d.Id).ToArray());

        Assert.NotNull(page2);
        Assert.Equal(3, page2.TotalCount);
        Assert.Equal(2, page2.Page);
        Assert.Equal([first], page2.Items.Select(d => d.Id).ToArray());
    }

    [Fact]
    public async Task GetDecks_DoesNotReturnDecksOfOtherLearnerOrCommunity()
    {
        var owner = Learner.New();
        using var ownerClient = fixture.CreateClient(owner);
        await ownerClient.CreateDeckAsync();

        using var otherLearner = fixture.CreateClient(owner with { Sub = Guid.NewGuid() });
        using var otherCommunity = fixture.CreateClient(owner with { CommunityId = Learner.New().CommunityId });

        var forOtherLearner = await otherLearner.GetFromJsonAsync<PagedResult<DeckListItem>>("api/decks");
        var forOtherCommunity = await otherCommunity.GetFromJsonAsync<PagedResult<DeckListItem>>("api/decks");

        Assert.NotNull(forOtherLearner);
        Assert.Empty(forOtherLearner.Items);
        Assert.Equal(0, forOtherLearner.TotalCount);
        Assert.NotNull(forOtherCommunity);
        Assert.Empty(forOtherCommunity.Items);
        Assert.Equal(0, forOtherCommunity.TotalCount);
    }
}
