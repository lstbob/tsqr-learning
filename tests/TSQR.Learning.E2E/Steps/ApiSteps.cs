using System.Text.Json;
using Reqnroll;
using TSQR.Learning.E2E.Support;

namespace TSQR.Learning.E2E.Steps;

[Binding]
public sealed class ApiSteps(ScenarioState state)
{
    private static readonly SemaphoreSlim LoginGate = new(1, 1);
    private static string? cachedToken;
    private static DateTime cachedUntil;

    [Given("I am signed in as the admin")]
    public async Task GivenIAmSignedInAsTheAdmin()
    {
        await LoginGate.WaitAsync();
        try
        {
            if (cachedToken is null || DateTime.UtcNow >= cachedUntil)
            {
                cachedToken = await LoginAsAdmin();
                cachedUntil = DateTime.UtcNow.AddMinutes(2);
            }

            state.AccessToken = cachedToken;
        }
        finally
        {
            LoginGate.Release();
        }
    }

    private async Task<string> LoginAsAdmin()
    {
        var body = JsonSerializer.Serialize(new { email = E2EConfig.AdminEmail, password = E2EConfig.AdminPassword });
        for (var attempt = 1; ; attempt++)
        {
            await Send(HttpMethod.Post, "/api/auth/login", body, authorize: false);
            if ((int)Response.StatusCode != 429 || attempt == 6)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(15));
        }

        Assert.True(Response.IsSuccessStatusCode, $"Admin sign-in failed with status {(int)Response.StatusCode}.");

        using var json = JsonDocument.Parse(state.Body!);
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    [Given("I am not signed in")]
    public void GivenIAmNotSignedIn() => state.AccessToken = null;

    [When("I send a GET request to {string}")]
    public Task WhenIGet(string path) => Send(HttpMethod.Get, path, null);

    [When("I send a POST request to {string} with body:")]
    public Task WhenIPost(string path, string body) => Send(HttpMethod.Post, path, body);

    [When("I send a PATCH request to {string} with body:")]
    public Task WhenIPatch(string path, string body) => Send(HttpMethod.Patch, path, body);

    [When("I send a DELETE request to {string}")]
    public Task WhenIDelete(string path) => Send(HttpMethod.Delete, path, null);

    [Then("the response status is {int}")]
    public void ThenTheResponseStatusIs(int status) => Assert.Equal(status, (int)Response.StatusCode);

    [Then("the response status is not a server error")]
    public void ThenTheResponseStatusIsNotAServerError() =>
        Assert.True((int)Response.StatusCode < 500, $"Status was {(int)Response.StatusCode}.");

    [Then("the response JSON has {string}")]
    public void ThenTheResponseJsonHas(string jsonPath) =>
        Assert.True(TryResolve(jsonPath, out _), $"The response JSON has no value at \"{jsonPath}\".");

    [Then("the response JSON {string} is {string}")]
    public void ThenTheResponseJsonIs(string jsonPath, string value)
    {
        Assert.True(TryResolve(jsonPath, out var element), $"The response JSON has no value at \"{jsonPath}\".");
        var actual = element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText();
        Assert.Equal(value, actual);
    }

    [Then("the response header {string} is {string}")]
    public void ThenTheResponseHeaderIs(string name, string value)
    {
        Assert.True(TryGetHeader(name, out var actual), $"The response has no header \"{name}\".");
        Assert.Equal(value, actual);
    }

    [Then("the response header {string} exists")]
    public void ThenTheResponseHeaderExists(string name) =>
        Assert.True(TryGetHeader(name, out _), $"The response has no header \"{name}\".");

    private HttpResponseMessage Response => state.Response ?? throw new InvalidOperationException("No request was sent.");

    private Task Send(HttpMethod method, string path, string? body, bool authorize = true) =>
        state.SendAsync(method, path, body, authorize);

    private bool TryGetHeader(string name, out string? value)
    {
        value = null;
        if (Response.Headers.TryGetValues(name, out var values) || Response.Content.Headers.TryGetValues(name, out values))
        {
            value = string.Join(",", values);
            return true;
        }

        return false;
    }

    private bool TryResolve(string jsonPath, out JsonElement element)
    {
        state.Json ??= JsonDocument.Parse(state.Body ?? string.Empty);
        element = state.Json.RootElement;
        foreach (var segment in jsonPath.Split('.'))
        {
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(segment, out var child))
            {
                element = child;
            }
            else if (element.ValueKind == JsonValueKind.Array
                     && int.TryParse(segment, out var index)
                     && index >= 0
                     && index < element.GetArrayLength())
            {
                element = element[index];
            }
            else
            {
                return false;
            }
        }

        return true;
    }
}
