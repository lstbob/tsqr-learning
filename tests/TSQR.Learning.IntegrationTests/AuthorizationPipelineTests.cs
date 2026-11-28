using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.IntegrationTests;

[Collection(LearningCollection.Name)]
public sealed class AuthorizationPipelineTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Request_WithoutCommunityIdClaim_Returns403()
    {
        using var client = fixture.CreateClient(TestTokens.Create(Guid.NewGuid().ToString(), communityId: null));

        var response = await client.GetAsync("api/decks");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithNonGuidSub_Returns403()
    {
        using var client = fixture.CreateClient(TestTokens.Create("not-a-guid", "1000"));

        var response = await client.GetAsync("api/decks");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithoutToken_Returns401()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("api/decks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_SignedWithOtherKey_Returns401()
    {
        using var otherKey = RSA.Create(2048);
        using var client = fixture.CreateClient(
            TestTokens.Create(Guid.NewGuid().ToString(), "1000", signingKey: otherKey));

        var response = await client.GetAsync("api/decks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_WithWrongAudience_Returns401()
    {
        using var client = fixture.CreateClient(
            TestTokens.Create(Guid.NewGuid().ToString(), "1000", audience: "tsqr-gateway"));

        var response = await client.GetAsync("api/decks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCardOfOtherLearner_RecordReview_Returns404()
    {
        var owner = Learner.New();
        using var ownerClient = fixture.CreateClient(owner);
        var deckId = await ownerClient.CreateDeckAsync();
        var cardId = await ownerClient.CreateCardAsync(deckId);
        using var otherClient = fixture.CreateClient(owner with { Sub = Guid.NewGuid() });

        var response = await otherClient.PostAsJsonAsync(
            $"api/cards/{cardId}/reviews", new RecordReviewRequest("hello", 3, true));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
