using System.Net;
using System.Net.Http.Json;
using Fluxo.Api.Tests.Infrastructure;

namespace Fluxo.Api.Tests;

public sealed class HardeningTests
{
    [Fact]
    public async Task Session_endpoint_is_rate_limited()
    {
        using var factory = new FluxoApiFactory();
        factory.Settings["FLUXO_RATE_SESSION_PER_MINUTE"] = "3";
        var client = factory.CreateClient();

        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            codes.Add((await client.PostAsJsonAsync("/api/session/demo", new { passcode = "errada" })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized,
            HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests], codes);
    }

    [Fact]
    public async Task Api_endpoints_are_rate_limited()
    {
        using var factory = new FluxoApiFactory();
        factory.Settings["FLUXO_RATE_API_PER_MINUTE"] = "2";
        factory.Upstream.RespondJson(HttpStatusCode.OK, "[]");
        var client = await factory.AuthorizedAsync();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/catalog")).StatusCode);
    }

    [Theory]
    [InlineData("FLUXO_JWT_KEY", "curta-demais")]
    [InlineData("FLUXO_JWT_KEY", null)]
    [InlineData("FLUXO_DEMO_PASSCODE", null)]
    [InlineData("FLUXO_INTERNAL_TOKEN", null)]
    [InlineData("FLUXO_PYTHON_URL", "http://example.com:8056")]
    [InlineData("FLUXO_PROTOCOLS_DB", "C:/temp/protocols.sqlite")]
    public void Startup_fails_on_missing_or_unsafe_configuration(string key, string? value)
    {
        using var factory = new FluxoApiFactory();
        factory.Settings[key] = value;
        var ex = Record.Exception(() => factory.CreateClient());
        Assert.NotNull(ex);
        if (value is not null) Assert.DoesNotContain(value, ex.ToString());
    }

    [Fact]
    public async Task File_database_is_allowed_under_dot_local()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, ".local", Guid.NewGuid().ToString("N"));
        using (var factory = new FluxoApiFactory())
        {
            factory.Settings["FLUXO_PROTOCOLS_DB"] = Path.Combine(dir, "protocols.sqlite");
            var request = new HttpRequestMessage(HttpMethod.Get, "/internal/protocols/HZ-1042");
            request.Headers.Add("X-Fluxo-Internal", FluxoApiFactory.InternalToken);
            Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().SendAsync(request)).StatusCode);
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(dir, recursive: true);
    }

    [Fact]
    public async Task Responses_carry_basic_security_headers()
    {
        using var factory = new FluxoApiFactory();
        var response = await factory.CreateClient().PostAsJsonAsync("/api/session/demo", new { passcode = "x" });
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
    }
}
