using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Fluxo.Api.Tests.Infrastructure;

namespace Fluxo.Api.Tests;

public sealed class InternalProtocolTests : IClassFixture<FluxoApiFactory>
{
    private readonly FluxoApiFactory _factory;
    public InternalProtocolTests(FluxoApiFactory factory) => _factory = factory;

    private Task<HttpResponseMessage> GetAsync(string path, string? internalToken = FluxoApiFactory.InternalToken, string? bearer = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (internalToken is not null) request.Headers.Add("X-Fluxo-Internal", internalToken);
        if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return _factory.CreateClient().SendAsync(request);
    }

    [Fact]
    public async Task Seeded_synthetic_protocol_is_returned_with_contract_fields()
    {
        var response = await GetAsync("/internal/protocols/HZ-1042");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal(["id", "status", "team", "nextStep"], root.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal("HZ-1042", root.GetProperty("id").GetString());
        Assert.Equal("Em análise", root.GetProperty("status").GetString());
        Assert.Equal("Operações", root.GetProperty("team").GetString());
        Assert.Equal("Retorno em 2 dias úteis", root.GetProperty("nextStep").GetString());
    }

    [Fact]
    public async Task Second_seeded_protocol_exists()
    {
        var response = await GetAsync("/internal/protocols/HZ-2087");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_valid_id_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/internal/protocols/HZ-9999")).StatusCode);
    }

    [Theory]
    [InlineData("hz-1042")]
    [InlineData("HZ-104")]
    [InlineData("HZ-10420")]
    [InlineData("HZ-1O42")]
    [InlineData("HZ-١٠٤٢")]
    [InlineData("HZ-1042%20")]
    [InlineData("HZ-1042'%20OR%20'1'='1")]
    [InlineData("%20HZ-1042")]
    public async Task Ids_outside_strict_pattern_return_400(string id)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsync($"/internal/protocols/{id}")).StatusCode);
    }

    [Fact]
    public async Task Missing_or_wrong_internal_header_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/internal/protocols/HZ-1042", internalToken: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/internal/protocols/HZ-1042", internalToken: "errado")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/internal/protocols/HZ-1042", internalToken: FluxoApiFactory.InternalToken + "x")).StatusCode);
    }

    [Fact]
    public async Task Valid_jwt_alone_does_not_grant_internal_access()
    {
        var token = await _factory.CreateClient().GetTokenAsync();
        var response = await GetAsync("/internal/protocols/HZ-1042", internalToken: null, bearer: token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
