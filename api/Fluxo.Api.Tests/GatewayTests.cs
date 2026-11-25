using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Fluxo.Api.Tests.Infrastructure;

namespace Fluxo.Api.Tests;

public sealed class GatewayTests : IClassFixture<FluxoApiFactory>
{
    private readonly FluxoApiFactory _factory;

    public GatewayTests(FluxoApiFactory factory)
    {
        _factory = factory;
        _factory.Upstream.Requests.Clear();
    }

    [Theory]
    [InlineData("GET", "/api/catalog")]
    [InlineData("POST", "/api/chat")]
    public async Task Catalog_and_chat_require_bearer_token(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "POST") request.Content = JsonContent.Create(new { message = "Olá" });
        var response = await _factory.CreateClient().SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_factory.Upstream.Requests);
    }

    [Fact]
    public async Task Catalog_proxies_python_catalog_unchanged_with_internal_header()
    {
        const string upstreamJson = """[{"id":"POL-RH-01","title":"Férias","sections":[{"id":"s1","title":"Prazo"}]}]""";
        _factory.Upstream.RespondJson(HttpStatusCode.OK, upstreamJson);
        var client = await _factory.AuthorizedAsync();

        var response = await client.GetAsync("/api/catalog");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(upstreamJson, await response.Content.ReadAsStringAsync());
        var sent = Assert.Single(_factory.Upstream.Requests);
        Assert.Equal(HttpMethod.Get, sent.Method);
        Assert.Equal("http://127.0.0.1:8056/catalog", sent.Uri.ToString());
        Assert.Equal(FluxoApiFactory.InternalToken, sent.InternalHeader);
    }

    [Fact]
    public async Task Chat_forwards_message_json_and_returns_python_payload_unchanged()
    {
        const string upstreamJson = """{"answer":"Prazo de 30 dias.","sources":[{"id":"POL-RH-01","title":"Férias","section":"Prazo"}],"route":"policy"}""";
        _factory.Upstream.RespondJson(HttpStatusCode.OK, upstreamJson);
        var client = await _factory.AuthorizedAsync();

        var response = await client.PostAsJsonAsync("/api/chat", new { message = "Qual o prazo para pedir férias?" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(upstreamJson, await response.Content.ReadAsStringAsync());
        var sent = Assert.Single(_factory.Upstream.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("http://127.0.0.1:8056/ask", sent.Uri.ToString());
        Assert.Equal(FluxoApiFactory.InternalToken, sent.InternalHeader);
        using var body = JsonDocument.Parse(sent.Body!);
        Assert.Equal("Qual o prazo para pedir férias?", body.RootElement.GetProperty("message").GetString());
        Assert.Single(body.RootElement.EnumerateObject());
    }

    [Fact]
    public async Task Chat_accepts_exactly_500_characters()
    {
        _factory.Upstream.RespondJson(HttpStatusCode.OK, """{"answer":"ok"}""");
        var client = await _factory.AuthorizedAsync();
        var response = await client.PostAsJsonAsync("/api/chat", new { message = new string('a', 500) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("{\"message\":\"\"}")]
    [InlineData("{\"message\":\"   \"}")]
    [InlineData("{\"message\":null}")]
    [InlineData("{\"message\":42}")]
    [InlineData("{\"message\":[\"a\"]}")]
    [InlineData("{}")]
    [InlineData("{\"message\":\"a\\u0000b\"}")]
    [InlineData("nao-json")]
    public async Task Chat_rejects_invalid_payloads_without_calling_python(string body)
    {
        var client = await _factory.AuthorizedAsync();
        var response = await client.PostAsync("/api/chat", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_factory.Upstream.Requests);
    }

    [Fact]
    public async Task Chat_rejects_501_characters_without_calling_python()
    {
        var client = await _factory.AuthorizedAsync();
        var response = await client.PostAsJsonAsync("/api/chat", new { message = new string('a', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_factory.Upstream.Requests);
    }

    [Fact]
    public async Task Upstream_error_details_are_sanitized()
    {
        _factory.Upstream.RespondJson(HttpStatusCode.InternalServerError,
            """{"detail":"Traceback ... C:\\segredo\\model.gguf token=abc"}""");
        var client = await _factory.AuthorizedAsync();

        var response = await client.PostAsJsonAsync("/api/chat", new { message = "pergunta" });
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("Traceback", text);
        Assert.DoesNotContain("segredo", text);
        Assert.Contains("error", text);
    }

    [Fact]
    public async Task Upstream_unreachable_returns_502()
    {
        _factory.Upstream.Responder = (_, _) => throw new HttpRequestException("Connection refused (127.0.0.1:8056)");
        var client = await _factory.AuthorizedAsync();
        var response = await client.GetAsync("/api/catalog");
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("8056", text);
    }

    [Fact]
    public async Task Upstream_timeout_returns_504()
    {
        _factory.Upstream.Responder = (_, _) => throw new TaskCanceledException("timeout", new TimeoutException());
        var client = await _factory.AuthorizedAsync();
        var response = await client.PostAsJsonAsync("/api/chat", new { message = "pergunta" });
        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Theory]
    [InlineData("{\"not\":\"an array\"}")]
    [InlineData("<html>erro</html>")]
    public async Task Catalog_with_unexpected_upstream_shape_returns_502(string payload)
    {
        _factory.Upstream.RespondJson(HttpStatusCode.OK, payload);
        var client = await _factory.AuthorizedAsync();
        var response = await client.GetAsync("/api/catalog");
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("erro</html>", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Raw_prompt_is_never_written_to_logs()
    {
        _factory.Upstream.RespondJson(HttpStatusCode.OK, """{"answer":"ok"}""");
        var client = await _factory.AuthorizedAsync();
        const string prompt = "PROMPT-SENSIVEL-QUE-NAO-PODE-IR-PARA-LOG";
        await client.PostAsJsonAsync("/api/chat", new { message = prompt });
        _factory.Upstream.RespondJson(HttpStatusCode.InternalServerError, "{}");
        await client.PostAsJsonAsync("/api/chat", new { message = prompt });
        Assert.DoesNotContain(prompt, _factory.Logs.All);
        Assert.DoesNotContain(FluxoApiFactory.InternalToken, _factory.Logs.All);
    }

    [Fact]
    public async Task Swagger_documents_public_routes_and_bearer_but_hides_internal_endpoint()
    {
        var response = await _factory.CreateClient().GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/session/demo", json);
        Assert.Contains("/api/catalog", json);
        Assert.Contains("/api/chat", json);
        Assert.Contains("bearer", json);
        Assert.DoesNotContain("/internal", json);
        Assert.DoesNotContain("X-Fluxo-Internal", json);

        var ui = await _factory.CreateClient().GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
    }
}
