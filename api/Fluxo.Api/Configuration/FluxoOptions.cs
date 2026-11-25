using System.Text;

namespace Fluxo.Api.Configuration;

/// <summary>
/// Local demo settings. Secrets come only from environment variables (FLUXO_*); there are no defaults for secrets.
/// </summary>
public sealed class FluxoOptions
{
    public const string Issuer = "fluxo-ia-local";
    public const string Audience = "fluxo-ia-demo";
    public const string DemoScope = "fluxo.demo";
    public const string DefaultPythonUrl = "http://127.0.0.1:8056";

    public string? JwtKey { get; set; }
    public string? DemoPasscode { get; set; }
    public string? InternalToken { get; set; }
    public string PythonBaseUrl { get; set; } = DefaultPythonUrl;
    public int TokenTtlMinutes { get; set; } = 15;
    public int UpstreamTimeoutSeconds { get; set; } = 60;
    public int SessionRequestsPerMinute { get; set; } = 5;
    public int ApiRequestsPerMinute { get; set; } = 30;
    public int InternalRequestsPerMinute { get; set; } = 120;
    public string? ProtocolsDbPath { get; set; }
    public bool EnableSwagger { get; set; } = true;
    public string[] CorsOrigins { get; set; } = ["http://localhost:4200", "http://127.0.0.1:4200"];

    public static void Bind(FluxoOptions o, IConfiguration cfg)
    {
        o.JwtKey = cfg["FLUXO_JWT_KEY"];
        o.DemoPasscode = cfg["FLUXO_DEMO_PASSCODE"];
        o.InternalToken = cfg["FLUXO_INTERNAL_TOKEN"];
        o.PythonBaseUrl = string.IsNullOrWhiteSpace(cfg["FLUXO_PYTHON_URL"]) ? DefaultPythonUrl : cfg["FLUXO_PYTHON_URL"]!.Trim();
        o.TokenTtlMinutes = ReadInt(cfg, "FLUXO_JWT_TTL_MINUTES", 15);
        o.UpstreamTimeoutSeconds = ReadInt(cfg, "FLUXO_UPSTREAM_TIMEOUT_SECONDS", 60);
        o.SessionRequestsPerMinute = ReadInt(cfg, "FLUXO_RATE_SESSION_PER_MINUTE", 5);
        o.ApiRequestsPerMinute = ReadInt(cfg, "FLUXO_RATE_API_PER_MINUTE", 30);
        o.InternalRequestsPerMinute = ReadInt(cfg, "FLUXO_RATE_INTERNAL_PER_MINUTE", 120);
        o.ProtocolsDbPath = string.IsNullOrWhiteSpace(cfg["FLUXO_PROTOCOLS_DB"]) ? null : cfg["FLUXO_PROTOCOLS_DB"]!.Trim();
        o.EnableSwagger = !string.Equals(cfg["FLUXO_ENABLE_SWAGGER"], "false", StringComparison.OrdinalIgnoreCase);
        var cors = cfg["FLUXO_CORS_ORIGINS"];
        if (cors is not null)
        {
            o.CorsOrigins = cors.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }

    private static int ReadInt(IConfiguration cfg, string key, int fallback) =>
        int.TryParse(cfg[key], out var v) ? v : fallback;

    /// <summary>Returns validation errors (never echoing secret values).</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(JwtKey) || Encoding.UTF8.GetByteCount(JwtKey) < 32)
            errors.Add("FLUXO_JWT_KEY must be set with at least 32 UTF-8 bytes.");
        if (string.IsNullOrEmpty(DemoPasscode))
            errors.Add("FLUXO_DEMO_PASSCODE must be set (no default).");
        if (string.IsNullOrEmpty(InternalToken) || Encoding.UTF8.GetByteCount(InternalToken) < 16)
            errors.Add("FLUXO_INTERNAL_TOKEN must be set with at least 16 UTF-8 bytes.");
        if (!Uri.TryCreate(PythonBaseUrl, UriKind.Absolute, out var py) || py.Scheme is not ("http" or "https") || !IsLoopback(py))
            errors.Add("FLUXO_PYTHON_URL must be an absolute http(s) loopback URL.");
        if (TokenTtlMinutes is < 1 or > 60)
            errors.Add("FLUXO_JWT_TTL_MINUTES must be between 1 and 60.");
        if (UpstreamTimeoutSeconds is < 1 or > 120)
            errors.Add("FLUXO_UPSTREAM_TIMEOUT_SECONDS must be between 1 and 120.");
        if (SessionRequestsPerMinute < 1 || ApiRequestsPerMinute < 1 || InternalRequestsPerMinute < 1)
            errors.Add("FLUXO_RATE_* limits must be positive.");
        if (ProtocolsDbPath is not null && !IsUnderLocalDir(ProtocolsDbPath))
            errors.Add("FLUXO_PROTOCOLS_DB must point inside a '.local' directory (or be unset for in-memory).");
        foreach (var origin in CorsOrigins)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var u) || !IsLoopback(u))
                errors.Add("FLUXO_CORS_ORIGINS accepts only loopback origins.");
        }
        return errors;
    }

    public static bool IsLoopback(Uri uri) =>
        uri.IsLoopback || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase);

    public static bool IsUnderLocalDir(string path)
    {
        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        while (!string.IsNullOrEmpty(dir))
        {
            if (string.Equals(Path.GetFileName(dir), ".local", StringComparison.OrdinalIgnoreCase)) return true;
            dir = Path.GetDirectoryName(dir);
        }
        return false;
    }
}
