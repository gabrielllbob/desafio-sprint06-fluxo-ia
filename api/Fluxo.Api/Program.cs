using System.Threading.RateLimiting;
using Fluxo.Api;
using Fluxo.Api.Configuration;
using Fluxo.Api.Contracts;
using Fluxo.Api.Data;
using Fluxo.Api.Services;
using Fluxo.Api.Upstream;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Loopback only by default; override with --urls / ASPNETCORE_URLS if needed.
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) && string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_URLS"]))
{
    builder.WebHost.UseUrls("http://127.0.0.1:5086");
}
builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 32 * 1024;
});

builder.Services.AddOptions<FluxoOptions>()
    .Configure<IConfiguration>(FluxoOptions.Bind)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<FluxoOptions>, FluxoOptionsValidator>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISessionService, SessionService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();
builder.Services.AddScoped<IAssistantUpstreamClient, AssistantUpstreamClient>();
builder.Services.AddSingleton<ProtocolDatabase>();
builder.Services.AddScoped<IProtocolRepository, SqliteProtocolRepository>();
builder.Services.AddScoped<IProtocolService, ProtocolService>();

builder.Services.AddHttpClient(AssistantUpstreamClient.ClientName, (sp, client) =>
    {
        var o = sp.GetRequiredService<IOptions<FluxoOptions>>().Value;
        client.BaseAddress = new Uri(o.PythonBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(o.UpstreamTimeoutSeconds);
        client.DefaultRequestHeaders.Add(Fluxo.Api.Security.InternalTokenAttribute.HeaderName, o.InternalToken);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        ConnectTimeout = TimeSpan.FromSeconds(5),
    })
    .RemoveAllLoggers(); // avoid default per-request logging noise; client logs sanitized events itself

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<FluxoOptions>>((jwt, fluxo) =>
    {
        var o = fluxo.Value;
        jwt.MapInboundClaims = false;
        jwt.RequireHttpsMetadata = false; // loopback-only demo
        jwt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = FluxoOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = FluxoOptions.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = SessionService.SigningKey(o),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthPolicies.Demo, p => p.RequireAuthenticatedUser().RequireClaim("scope", FluxoOptions.DemoScope));

builder.Services.AddRateLimiter(rl =>
{
    rl.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    rl.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new ErrorResponse("Muitas requisições. Aguarde e tente novamente."), ct);
    };
    rl.AddPolicy(RateLimitPolicies.Session, ctx => PerClient(ctx, RateLimitPolicies.Session, o => o.SessionRequestsPerMinute));
    rl.AddPolicy(RateLimitPolicies.Api, ctx => PerClient(ctx, RateLimitPolicies.Api, o => o.ApiRequestsPerMinute));
    rl.AddPolicy(RateLimitPolicies.Internal, ctx => PerClient(ctx, RateLimitPolicies.Internal, o => o.InternalRequestsPerMinute));
});

builder.Services.AddCors();
builder.Services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
    .Configure<IOptions<FluxoOptions>>((cors, fluxo) =>
        cors.AddDefaultPolicy(p => p.WithOrigins(fluxo.Value.CorsOrigins)
            .WithMethods("GET", "POST")
            .WithHeaders("Authorization", "Content-Type")));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(api =>
    {
        // Generic validation errors: never echo request bodies (passcode/prompt) back.
        api.InvalidModelStateResponseFactory = _ =>
            new BadRequestObjectResult(new ErrorResponse("Requisição inválida.")) { ContentTypes = { "application/json" } };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(s =>
{
    s.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Fluxo IA Gateway (demo local)",
        Version = "v1",
        Description = "Gateway ASP.NET Core para o assistente Fluxo IA. JWT de demonstração local; não é autenticação de produção.",
    });
    s.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Obtenha o token em POST /api/session/demo e cole apenas o valor do token.",
    });
    s.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = [],
    });
    var xml = Path.Combine(AppContext.BaseDirectory, "Fluxo.Api.xml");
    if (File.Exists(xml)) s.IncludeXmlComments(xml);
});

var app = builder.Build();

// Fail fast on invalid configuration and create/seed the synthetic SQLite store.
_ = app.Services.GetRequiredService<IOptions<FluxoOptions>>().Value;
_ = app.Services.GetRequiredService<ProtocolDatabase>();

app.UseExceptionHandler(handler => handler.Run(async ctx =>
{
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await ctx.Response.WriteAsJsonAsync(new ErrorResponse("Erro interno."));
}));

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (!ctx.Request.Path.StartsWithSegments("/swagger"))
    {
        ctx.Response.Headers.CacheControl = "no-store";
        ctx.Response.Headers.XFrameOptions = "DENY";
    }
    await next();
});

if (app.Services.GetRequiredService<IOptions<FluxoOptions>>().Value.EnableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI(ui =>
    {
        ui.SwaggerEndpoint("/swagger/v1/swagger.json", "Fluxo IA v1");
        ui.RoutePrefix = "swagger";
    });
}

app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static RateLimitPartition<string> PerClient(HttpContext ctx, string policy, Func<FluxoOptions, int> limit)
{
    var key = $"{policy}:{ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    return RateLimitPartition.GetFixedWindowLimiter(key, _ =>
    {
        var o = ctx.RequestServices.GetRequiredService<IOptions<FluxoOptions>>().Value;
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit(o),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        };
    });
}

public partial class Program;
