using Fluxo.Api.Upstream;

namespace Fluxo.Api.Services;

public interface IAssistantService
{
    Task<UpstreamResult> GetCatalogAsync(CancellationToken ct);
    Task<UpstreamResult> AskAsync(string message, CancellationToken ct);
}

public static class ChatRules
{
    public const int MaxMessageLength = 500;

    /// <summary>Returns null when valid, otherwise a user-safe error (never echoing the message).</summary>
    public static string? Validate(string? message)
    {
        if (message is null || string.IsNullOrWhiteSpace(message))
            return "O campo 'message' é obrigatório.";
        if (message.Length > MaxMessageLength)
            return $"A mensagem deve ter no máximo {MaxMessageLength} caracteres.";
        foreach (var c in message)
        {
            if (char.IsControl(c) && c is not ('\n' or '\r' or '\t'))
                return "A mensagem contém caracteres de controle não permitidos.";
        }
        return null;
    }
}

public sealed class AssistantService(IAssistantUpstreamClient upstream, ILogger<AssistantService> logger) : IAssistantService
{
    public Task<UpstreamResult> GetCatalogAsync(CancellationToken ct) => upstream.GetCatalogAsync(ct);

    public async Task<UpstreamResult> AskAsync(string message, CancellationToken ct)
    {
        if (ChatRules.Validate(message) is not null)
            throw new ArgumentException("Message must be validated before forwarding.", nameof(message));
        var result = await upstream.AskAsync(message, ct);
        // Only metadata is logged; the prompt text is never written to logs.
        logger.LogInformation("Chat forwarded (length {Length}) -> {Status}", message.Length, result.Status);
        return result;
    }
}
