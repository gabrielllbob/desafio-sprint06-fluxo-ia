using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fluxo.Api.Tests.Infrastructure;

public static class ApiHelpers
{
    public static async Task<string> GetTokenAsync(this HttpClient client, string passcode = FluxoApiFactory.Passcode)
    {
        var response = await client.PostAsJsonAsync("/api/session/demo", new { passcode });
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    public static async Task<HttpClient> AuthorizedAsync(this FluxoApiFactory factory)
    {
        var client = factory.CreateClient();
        var token = await client.GetTokenAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
