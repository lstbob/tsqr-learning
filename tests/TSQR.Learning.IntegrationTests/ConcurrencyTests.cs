using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TSQR.Learning.Domain;
using TSQR.Learning.Domain.Aggregates.CardAggregate;
using TSQR.Learning.Infrastructure.Dapper.Repositories;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.IntegrationTests;

[Collection(LearningCollection.Name)]
public sealed class ConcurrencyTests(PostgresFixture fixture)
{
    [Fact]
    public async Task RecordReview_WithStaleRowVersion_Returns409()
    {
        var connectionString = fixture.ConnectionString;
        await using var staleFactory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<CardRepository>();
                services.AddScoped<IRepository<Card, CardId>>(sp =>
                    new StaleReadCardRepository(sp.GetRequiredService<CardRepository>(), connectionString));
            }));
        using var client = PostgresFixture.CreateClient(staleFactory, TestTokens.For(Learner.New()));
        var deckId = await client.CreateDeckAsync();
        var cardId = await client.CreateCardAsync(deckId);

        var response = await client.PostAsJsonAsync(
            $"api/cards/{cardId}/reviews", new RecordReviewRequest("hello", 3, true));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Cards", problem.RootElement.GetProperty("entity").GetString());

        await using var connection = await fixture.OpenConnectionAsync();
        var reviewCount = await connection.ExecuteScalarAsync<int>(
            "SELECT ReviewCount FROM Cards WHERE Id = @Id", new { Id = cardId });
        var storedReviews = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Reviews WHERE CardId = @CardId", new { CardId = cardId });
        Assert.Equal(0, reviewCount);
        Assert.Equal(0, storedReviews);
    }
}
