using System.Text.Json;
using Fluxo.Api.Contracts;
using Fluxo.Api.Services;
using Fluxo.Api.Upstream;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Fluxo.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.Demo)]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class AssistantController(IAssistantService assistant) : ControllerBase
{
    /// <summary>Policy catalog, relayed unchanged from the local Python service.</summary>
    [HttpGet("catalog")]
    [ProducesResponseType<JsonElement>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetCatalog(CancellationToken ct) =>
        ToActionResult(await assistant.GetCatalogAsync(ct));

    /// <summary>Asks the restricted agent. Body: {"message": "..."} (1-500 chars). Response relayed unchanged.</summary>
    [HttpPost("chat")]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<JsonElement>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request, CancellationToken ct)
    {
        var error = ChatRules.Validate(request.Message);
        if (error is not null) return BadRequest(new ErrorResponse(error));
        return ToActionResult(await assistant.AskAsync(request.Message!, ct));
    }

    private IActionResult ToActionResult(UpstreamResult result) => result.Status switch
    {
        UpstreamStatus.Ok => Content(result.Json!, "application/json; charset=utf-8"),
        UpstreamStatus.Timeout => Error(StatusCodes.Status504GatewayTimeout, "O serviço de consulta não respondeu a tempo."),
        UpstreamStatus.Rejected => Error(StatusCodes.Status422UnprocessableEntity, "A mensagem não foi aceita pelo serviço de consulta."),
        UpstreamStatus.Busy => Error(StatusCodes.Status503ServiceUnavailable, "Serviço de consulta ocupado. Tente novamente em instantes."),
        UpstreamStatus.Unavailable => Error(StatusCodes.Status502BadGateway, "Serviço de consulta indisponível."),
        _ => Error(StatusCodes.Status502BadGateway, "Falha no serviço de consulta."),
    };

    private ObjectResult Error(int status, string message) => StatusCode(status, new ErrorResponse(message));
}
