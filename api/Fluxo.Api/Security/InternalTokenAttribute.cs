using Fluxo.Api.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Fluxo.Api.Security;

/// <summary>
/// Requires the shared service-to-service header X-Fluxo-Internal (not a JWT). Runs before model binding.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class InternalTokenAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Fluxo-Internal";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<FluxoOptions>>().Value;
        var headers = context.HttpContext.Request.Headers[HeaderName];
        var provided = headers.Count == 1 ? headers[0] : null;
        if (!SecretComparer.FixedTimeEquals(provided, options.InternalToken))
        {
            context.Result = new ObjectResult(new { error = "Não autorizado." }) { StatusCode = StatusCodes.Status401Unauthorized };
        }
    }
}
