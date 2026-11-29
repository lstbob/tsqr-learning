using System.Net.Http.Json;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.IntegrationTests;

public sealed record CreatedResponse(int Id);

public static class ApiClientExtensions
{
    public static async Task<int> CreateDeckAsync(this HttpClient client, string name = "Spanish")
    {
        var response = await client.PostAsJsonAsync("api/decks", new CreateDeckRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }

    public static async Task<int> CreateCardAsync(
        this HttpClient client,
        int deckId,
        string cue = "hola",
        string expectedAnswer = "hello")
    {
        var response = await client.PostAsJsonAsync(
            "api/cards", new CreateCardRequest(deckId, cue, expectedAnswer));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }
}
