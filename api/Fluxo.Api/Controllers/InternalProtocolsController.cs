using Fluxo.Api.Contracts;
using Fluxo.Api.Security;
using Fluxo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Fluxo.Api.Controllers;

/// <summary>Service-to-service lookup used by the Python agent. Hidden from Swagger; requires X-Fluxo-Internal.</summary>
[ApiController]
[Route("internal/protocols")]
[ApiExplorerSettings(IgnoreApi = true)]
[AllowAnonymous]
[InternalToken]
[EnableRateLimiting(RateLimitPolicies.Internal)]
[Produces("application/json")]
public sealed class InternalProtocolsController(IProtocolService protocols) : ControllerBase
{
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        if (!protocols.IsValidId(id))
            return BadRequest(new ErrorResponse("Identificador de protocolo inválido. Formato: HZ-0000."));
        var protocol = await protocols.FindAsync(id, ct);
        return protocol is null
            ? NotFound(new ErrorResponse("Protocolo não encontrado."))
            : Ok(protocol);
    }
}
