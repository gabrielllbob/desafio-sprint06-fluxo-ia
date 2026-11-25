namespace Fluxo.Api.Contracts;

public sealed record DemoSessionRequest(string? Passcode);

public sealed record DemoSessionResponse(string Token, int ExpiresIn);

public sealed record ChatRequest(string? Message);

public sealed record ErrorResponse(string Error);

public sealed record ProtocolResponse(string Id, string Status, string Team, string NextStep);
