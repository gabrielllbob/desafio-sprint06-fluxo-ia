using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Fluxo.Api.Upstream;

public enum UpstreamStatus { Ok, Timeout, Unavailable, Rejected, Busy, Failed, InvalidResponse }

public sealed record UpstreamResult(UpstreamStatus Status, string? Json = null)
{
    public static UpstreamResult Success(string json) => new(UpstreamStatus.Ok, json);
}

/// <summary>Data-access boundary for the local Python RAG/agent service.</summary>
public interface IAssistantUpstreamClient
{
    Task<UpstreamResult> GetCatalogAsync(CancellationToken ct);
    Task<UpstreamResult> AskAsync(string message, CancellationToken ct);
}

public sealed class AssistantUpstreamClient(IHttpClientFactory factory, ILogger<AssistantUpstreamClient> logger) : IAssistantUpstreamClient
{
    public const string ClientName = "fluxo-python";
    private const int MaxResponseBytes = 2 * 1024 * 1024;

    public Task<UpstreamResult> GetCatalogAsync(CancellationToken ct) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Get, "catalog"), JsonValueKind.Array, "catalog", ct);

    public Task<UpstreamResult> AskAsync(string message, CancellationToken ct) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Post, "ask")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { message }), Encoding.UTF8, "application/json"),
        }, JsonValueKind.Object, "ask", ct);

    private async Task<UpstreamResult> SendAsync(Func<HttpRequestMessage> build, JsonValueKind expected, string op, CancellationToken ct)
    {
        var client = factory.CreateClient(ClientName);
        using var request = build();
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                // Upstream body is intentionally discarded: never relay internal error details.
                logger.LogWarning("Upstream {Operation} returned HTTP {StatusCode}", op, (int)response.StatusCode);
                return new UpstreamResult(MapStatus(response.StatusCode));
            }

            var json = await ReadBoundedAsync(response.Content, ct);
            if (json is null || !HasKind(json, expected))
            {
                logger.LogWarning("Upstream {Operation} returned an invalid payload", op);
                return new UpstreamResult(UpstreamStatus.InvalidResponse);
            }
            return UpstreamResult.Success(json);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Upstream {Operation} timed out", op);
            return new UpstreamResult(UpstreamStatus.Timeout);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Upstream {Operation} unavailable ({ErrorKind})", op, ex.HttpRequestError);
            return new UpstreamResult(UpstreamStatus.Unavailable);
        }
    }

    private static UpstreamStatus MapStatus(HttpStatusCode code) => code switch
    {
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.RequestEntityTooLarge => UpstreamStatus.Rejected,
        HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable => UpstreamStatus.Busy,
        HttpStatusCode.GatewayTimeout => UpstreamStatus.Timeout,
        _ => UpstreamStatus.Failed,
    };

    private static async Task<string?> ReadBoundedAsync(HttpContent content, CancellationToken ct)
    {
        if (content.Headers.ContentLength is > MaxResponseBytes) return null;
        await using var stream = await content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes) return null;
            buffer.Write(chunk, 0, read);
        }
        try
        {
            return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static bool HasKind(string json, JsonValueKind expected)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 64 });
            return doc.RootElement.ValueKind == expected;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
