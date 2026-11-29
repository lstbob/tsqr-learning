using System.Net.Http.Headers;
using System.Text;

namespace TSQR.Learning.E2E.Support;

public static class ScenarioStateExtensions
{
    public static async Task SendAsync(
        this ScenarioState state,
        HttpMethod method,
        string path,
        string? body,
        bool authorize = true)
    {
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        if (authorize && state.AccessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", state.AccessToken);
        }

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        state.Response?.Dispose();
        state.Response = await state.Api.SendAsync(request);
        state.Body = await state.Response.Content.ReadAsStringAsync();
        state.Json?.Dispose();
        state.Json = null;
    }
}
