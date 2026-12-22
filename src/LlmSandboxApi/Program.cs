using LlmSandboxApi.Services;
using Lupira.Auth.Service.AspNetCore;
using Lupira.Hosting.Defaults;
using Lupira.Hosting.Health;
using Lupira.Hosting.LanEdge;
using Lupira.Hosting.Observability;
using Lupira.Hosting.OpenApi;
using Lupira.Hosting.Problems;
using Lupira.Hosting.RateLimiting;
using Lupira.Mcp;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<SandboxOptions>(builder.Configuration.GetSection("Sandbox"));

// The code runner talks to a co-located Docker engine (the scoped socket-proxy in prod) and owns a
// concurrency gate, so it is a singleton.
builder.Services.AddSingleton<CodeRunner>();

// MCP agent surface. Mounted at /mcp over Streamable HTTP behind the service policy, and kept
// LAN/WireGuard-only (UseLanOnlySurfaces below).
builder.Services.AddLupiraMcp().WithToolsFromAssembly();

builder.Services.AddLupiraHealth();

// No Auth:Service = no caller admitted outside Development.
var serviceAuth = builder.Configuration.GetSection(ServiceAuthOptions.SectionName).Get<ServiceAuthOptions>() ?? new();
builder.Services.AddAuthentication().AddLupiraServiceAuth(serviceAuth);
builder.Services.AddAuthorization(o => o.AddLupiraServicePolicy(serviceAuth));

builder.Services.AddLupiraRateLimiter(builder.Configuration, defaultRequestsPerMinute: 60);

builder.AddLupiraDefaults(o => o.ForwardedHeaders = ForwardedHeaders.None);

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 4 * 1024 * 1024);

builder.Services.AddLupiraProblems();

builder.Services.AddOpenApi("v1", options => options.AddLupiraConventions(o =>
{
    o.Title = "LlmSandboxApi";
    o.Description =
        "Self-hosted code-execution sandbox for LLM agents, exposed over MCP at /mcp (LAN-only). " +
        "Runs untrusted Python/JavaScript in throwaway, network-isolated, resource-capped containers.";
    o.Security = ApiSecurity.Bearer(
        "Authentik client-credentials token for an allowlisted Lupira service. Send as `Authorization: Bearer <token>`.");
}));

builder.AddLupiraTelemetry("llm-sandbox-api");

var app = builder.Build();

app.UseLanOnlySurfaces("/mcp");
app.UseLupiraDefaults();
app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapLupiraOpenApi(o => o.Title = "LlmSandboxApi");
app.MapLupiraHealth();

app.MapLupiraMcp(policy: ServiceAuthHandler.SchemeName);

app.Run();

// Exposed for WebApplicationFactory<Program> in the integration tests.
public partial class Program;
