using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Fluxo.Api.Upstream;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fluxo.Api.Tests.Infrastructure;

/// <summary>Test host with synthetic secrets and a fake Python upstream (no network).</summary>
public sealed class FluxoApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "test-only-jwt-key-0123456789abcdef0123456789";
    public const string Passcode = "senha-demo-de-teste";
    public const string InternalToken = "test-internal-token-0123456789";

    public FakeUpstreamHandler Upstream { get; } = new();
    public CapturingLoggerProvider Logs { get; } = new();
    public Dictionary<string, string?> Settings { get; } = new()
    {
        ["FLUXO_JWT_KEY"] = JwtKey,
        ["FLUXO_DEMO_PASSCODE"] = Passcode,
        ["FLUXO_INTERNAL_TOKEN"] = InternalToken,
        ["FLUXO_PYTHON_URL"] = "http://127.0.0.1:8056",
        ["FLUXO_RATE_SESSION_PER_MINUTE"] = "1000",
        ["FLUXO_RATE_API_PER_MINUTE"] = "1000",
        ["FLUXO_RATE_INTERNAL_PER_MINUTE"] = "1000",
        ["FLUXO_PROTOCOLS_DB"] = null,
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(Settings));
        builder.ConfigureLogging(l => l.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        builder.ConfigureTestServices(services =>
            services.AddHttpClient(AssistantUpstreamClient.ClientName)
                .ConfigurePrimaryHttpMessageHandler(() => Upstream));
    }
}

public sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? InternalHeader, string? Body);

public sealed class FakeUpstreamHandler : HttpMessageHandler
{
    public ConcurrentQueue<RecordedRequest> Requests { get; } = new();
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder { get; set; } =
        (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    public void RespondJson(HttpStatusCode status, string json) =>
        Responder = (_, _) => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        request.Headers.TryGetValues("X-Fluxo-Internal", out var values);
        Requests.Enqueue(new RecordedRequest(request.Method, request.RequestUri!, values?.SingleOrDefault(), body));
        return await Responder(request, ct);
    }

    // The pooled handler chain may try to dispose us between tests; keep the instance reusable.
    protected override void Dispose(bool disposing) { }
}

public sealed class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Lines { get; } = new();
    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);
    public void Dispose() { }
    public string All => string.Join('\n', Lines);

    private sealed class Logger(CapturingLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            owner.Lines.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
    }
}
