using Fluxo.Api.Configuration;
using Microsoft.Extensions.Options;

namespace Fluxo.Api;

public static class AuthPolicies
{
    public const string Demo = "demo";
}

public static class RateLimitPolicies
{
    public const string Session = "session";
    public const string Api = "api";
    public const string Internal = "internal";
}

/// <summary>Reports which settings are invalid (names only, never values).</summary>
public sealed class FluxoOptionsValidator : IValidateOptions<FluxoOptions>
{
    public ValidateOptionsResult Validate(string? name, FluxoOptions options)
    {
        var errors = options.Validate();
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
