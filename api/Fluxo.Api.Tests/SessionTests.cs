using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Fluxo.Api.Tests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using JwtRegisteredClaimNames = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;

namespace Fluxo.Api.Tests;

public sealed class SessionTests : IClassFixture<FluxoApiFactory>
{
    private readonly FluxoApiFactory _factory;
    public SessionTests(FluxoApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Correct_passcode_issues_short_lived_hs256_token_with_issuer_and_audience()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/session/demo", new { passcode = FluxoApiFactory.Passcode });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("token").GetString()!;
        var jwt = new JsonWebToken(token);
        Assert.Equal("HS256", jwt.Alg);
        Assert.Equal("fluxo-ia-local", jwt.Issuer);
        Assert.Contains("fluxo-ia-demo", jwt.Audiences);
        Assert.True(jwt.ValidTo - jwt.IssuedAt <= TimeSpan.FromMinutes(15));
        Assert.Equal(900, doc.RootElement.GetProperty("expiresIn").GetInt32());
    }

    [Theory]
    [InlineData("errada")]
    [InlineData("senha-demo-de-teste ")]
    [InlineData("SENHA-DEMO-DE-TESTE")]
    public async Task Wrong_passcode_is_rejected(string passcode)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/session/demo", new { passcode });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("token", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"passcode\":\"\"}")]
    [InlineData("{\"passcode\":123}")]
    [InlineData("not json")]
    public async Task Malformed_session_request_returns_400(string body)
    {
        var response = await _factory.CreateClient().PostAsync("/api/session/demo",
            new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Passcode_is_never_written_to_logs()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/session/demo", new { passcode = "palpite-secreto-xyz" });
        await client.GetTokenAsync();
        Assert.DoesNotContain("palpite-secreto-xyz", _factory.Logs.All);
        Assert.DoesNotContain(FluxoApiFactory.Passcode, _factory.Logs.All);
    }

    [Fact]
    public async Task Tokens_signed_with_other_key_expired_or_wrong_audience_are_rejected()
    {
        var client = _factory.CreateClient();
        foreach (var token in new[]
        {
            Forge("outra-chave-qualquer-0123456789abcdef0123", "fluxo-ia-local", "fluxo-ia-demo", DateTime.UtcNow.AddMinutes(5)),
            Forge(FluxoApiFactory.JwtKey, "fluxo-ia-local", "fluxo-ia-demo", DateTime.UtcNow.AddMinutes(-5)),
            Forge(FluxoApiFactory.JwtKey, "fluxo-ia-local", "outra-audiencia", DateTime.UtcNow.AddMinutes(5)),
            Forge(FluxoApiFactory.JwtKey, "outro-emissor", "fluxo-ia-demo", DateTime.UtcNow.AddMinutes(5)),
            Forge(FluxoApiFactory.JwtKey, "fluxo-ia-local", "fluxo-ia-demo", DateTime.UtcNow.AddMinutes(5), scope: null),
        })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/catalog");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(request);
            Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, response.StatusCode.ToString());
        }
    }

    [Fact]
    public async Task Forged_token_with_correct_key_is_accepted_sanity_check()
    {
        _factory.Upstream.RespondJson(HttpStatusCode.OK, "[]");
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/catalog");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",
            Forge(FluxoApiFactory.JwtKey, "fluxo-ia-local", "fluxo-ia-demo", DateTime.UtcNow.AddMinutes(5)));
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
    }

    private static string Forge(string key, string issuer, string audience, DateTime expires, string? scope = "fluxo.demo")
    {
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, "demo-user") };
        if (scope is not null) claims.Add(new Claim("scope", scope));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = expires.AddMinutes(-10),
            NotBefore = expires.AddMinutes(-10),
            Expires = expires,
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
    }
}
