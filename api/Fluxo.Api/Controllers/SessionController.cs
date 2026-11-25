using Fluxo.Api.Contracts;
using Fluxo.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Fluxo.Api.Controllers;

[ApiController]
[Route("api/session")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitPolicies.Session)]
public sealed class SessionController(ISessionService sessions, ILogger<SessionController> logger) : ControllerBase
{
    /// <summary>Issues a short-lived local demo JWT (not a production login).</summary>
    [HttpPost("demo")]
    [RequestSizeLimit(4 * 1024)]
    [ProducesResponseType<DemoSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public ActionResult<DemoSessionResponse> CreateDemo([FromBody] DemoSessionRequest request)
    {
        if (string.IsNullOrEmpty(request.Passcode) || request.Passcode.Length > 256)
            return BadRequest(new ErrorResponse("O campo 'passcode' é obrigatório."));

        var issued = sessions.TryIssueDemoToken(request.Passcode);
        if (issued is null)
        {
            logger.LogWarning("Demo session rejected");
            return Unauthorized(new ErrorResponse("Passe de demonstração inválido."));
        }
        logger.LogInformation("Demo session issued");
        return Ok(new DemoSessionResponse(issued.Value.Token, issued.Value.ExpiresIn));
    }
}
