using System.Text.Json;
using Reqnroll;
using TSQR.Learning.E2E.Support;

namespace TSQR.Learning.E2E.Steps;

[Binding]
public sealed class LearningSteps(ScenarioState state, LearningState learning)
{
    [Given("I have a deck named {string}")]
    public async Task GivenIHaveADeckNamed(string name)
    {
        await CreateDeck(name);
        Assert.Equal(200, (int)Response.StatusCode);
    }

    [When("I create a deck named {string}")]
    public Task WhenICreateADeckNamed(string name) => CreateDeck(name);

    [Given("my deck has a card with cue {string} and answer {string}")]
    public async Task GivenMyDeckHasACard(string cue, string answer)
    {
        await CreateCard(cue, answer);
        Assert.Equal(200, (int)Response.StatusCode);
    }

    [When("I add a card with cue {string} and answer {string} to my deck")]
    public Task WhenIAddACard(string cue, string answer) => CreateCard(cue, answer);

    [When("I open my deck")]
    public Task WhenIOpenMyDeck() =>
        state.SendAsync(HttpMethod.Get, $"/api/learning/decks/{learning.DeckId}", null);

    [When("I list the cards of my deck")]
    public Task WhenIListTheCardsOfMyDeck() =>
        state.SendAsync(HttpMethod.Get, $"/api/learning/decks/{learning.DeckId}/cards", null);

    [When("I reveal my card with the typed answer {string}")]
    public Task WhenIRevealMyCard(string typedAnswer) =>
        state.SendAsync(
            HttpMethod.Post,
            $"/api/learning/cards/{learning.CardId}/reveal",
            JsonSerializer.Serialize(new { givenAnswer = typedAnswer }));

    [Given("I record a correct review of my card with {string} confidence")]
    [When("I record a correct review of my card with {string} confidence")]
    public Task WhenIRecordACorrectReview(string confidence) => RecordReview(confidence, wasCorrect: true);

    [Given("I record a wrong review of my card with {string} confidence")]
    [When("I record a wrong review of my card with {string} confidence")]
    public Task WhenIRecordAWrongReview(string confidence) => RecordReview(confidence, wasCorrect: false);

    [Then("the response JSON {string} is my deck name")]
    public void ThenTheResponseJsonIsMyDeckName(string jsonPath)
    {
        var element = Root;
        foreach (var segment in jsonPath.Split('.'))
        {
            Assert.True(element.TryGetProperty(segment, out element), $"The response JSON has no value at \"{jsonPath}\".");
        }

        Assert.Equal(learning.DeckName, element.GetString());
    }

    [Then("the response lists my deck")]
    public void ThenTheResponseListsMyDeck()
    {
        var item = FindItem(Root.GetProperty("items"), "id", learning.DeckId);
        Assert.True(item.HasValue, $"The deck list has no deck with id {learning.DeckId}.");
        Assert.Equal(learning.DeckName, item.Value.GetProperty("name").GetString());
    }

    [Then("the deck card list contains my card in box {int}")]
    public void ThenTheDeckCardListContainsMyCardInBox(int box)
    {
        var item = FindItem(Root.GetProperty("items"), "id", learning.CardId);
        Assert.True(item.HasValue, $"The card list has no card with id {learning.CardId}.");
        Assert.Equal(learning.CardCue, item.Value.GetProperty("cue").GetString());
        Assert.Equal(box, item.Value.GetProperty("box").GetInt32());
    }

    [Then("the practice queue contains my card")]
    public void ThenThePracticeQueueContainsMyCard() =>
        Assert.True(FindItem(Root, "cardId", learning.CardId).HasValue, $"The practice queue has no card with id {learning.CardId}.");

    [Then("the practice queue does not contain my card")]
    public void ThenThePracticeQueueDoesNotContainMyCard() =>
        Assert.False(FindItem(Root, "cardId", learning.CardId).HasValue, $"The practice queue has the card with id {learning.CardId}.");

    [Then("the practice queue entry of my card has no expected answer")]
    public void ThenThePracticeQueueEntryHasNoExpectedAnswer()
    {
        var item = FindItem(Root, "cardId", learning.CardId);
        Assert.True(item.HasValue, $"The practice queue has no card with id {learning.CardId}.");
        Assert.False(item.Value.TryGetProperty("expectedAnswer", out _), "The practice queue entry has an expected answer.");
    }

    private HttpResponseMessage Response => state.Response ?? throw new InvalidOperationException("No request was sent.");

    private JsonElement Root
    {
        get
        {
            state.Json ??= JsonDocument.Parse(state.Body ?? string.Empty);
            return state.Json.RootElement;
        }
    }

    private async Task CreateDeck(string name)
    {
        learning.DeckName = $"{name} {Guid.NewGuid():N}"[..(name.Length + 9)];
        await state.SendAsync(
            HttpMethod.Post,
            "/api/learning/decks",
            JsonSerializer.Serialize(new { name = learning.DeckName }));
        if (Response.IsSuccessStatusCode)
        {
            learning.DeckId = Root.GetProperty("id").GetInt32();
        }
    }

    private async Task CreateCard(string cue, string answer)
    {
        learning.CardCue = cue;
        await state.SendAsync(
            HttpMethod.Post,
            "/api/learning/cards",
            JsonSerializer.Serialize(new { deckId = learning.DeckId, cue, expectedAnswer = answer }));
        if (Response.IsSuccessStatusCode)
        {
            learning.CardId = Root.GetProperty("id").GetInt32();
        }
    }

    private Task RecordReview(string confidence, bool wasCorrect)
    {
        var level = confidence switch
        {
            "Low" => 1,
            "Medium" => 2,
            "High" => 3,
            _ => throw new ArgumentException($"Unknown confidence \"{confidence}\"."),
        };

        return state.SendAsync(
            HttpMethod.Post,
            $"/api/learning/cards/{learning.CardId}/reviews",
            JsonSerializer.Serialize(new { givenAnswer = "my typed answer", confidence = level, wasCorrect }));
    }

    private static JsonElement? FindItem(JsonElement list, string idProperty, int id)
    {
        foreach (var item in list.EnumerateArray())
        {
            if (item.TryGetProperty(idProperty, out var value) && value.GetInt32() == id)
            {
                return item;
            }
        }

        return null;
    }
}
