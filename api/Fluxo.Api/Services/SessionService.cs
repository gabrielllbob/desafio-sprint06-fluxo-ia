using System.Security.Claims;
using Fluxo.Api.Configuration;
using Fluxo.Api.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Fluxo.Api.Services;

public interface ISessionService
{
    /// <summary>Returns a short-lived demo JWT, or null when the passcode is wrong.</summary>
    (string Token, int ExpiresIn)? TryIssueDemoToken(string? passcode);
}

public sealed class SessionService(IOptions<FluxoOptions> options, TimeProvider clock) : ISessionService
{
    private readonly JsonWebTokenHandler _handler = new();

    public (string Token, int ExpiresIn)? TryIssueDemoToken(string? passcode)
    {
        var o = options.Value;
        if (!SecretComparer.FixedTimeEquals(passcode, o.DemoPasscode)) return null;

        var now = clock.GetUtcNow().UtcDateTime;
        var ttl = TimeSpan.FromMinutes(o.TokenTtlMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = FluxoOptions.Issuer,
            Audience = FluxoOptions.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(ttl),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, "demo-user"),
                new Claim("scope", FluxoOptions.DemoScope),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(o), SecurityAlgorithms.HmacSha256),
        };
        return (_handler.CreateToken(descriptor), (int)ttl.TotalSeconds);
    }

    public static SymmetricSecurityKey SigningKey(FluxoOptions o) =>
        new(System.Text.Encoding.UTF8.GetBytes(o.JwtKey!));
}
