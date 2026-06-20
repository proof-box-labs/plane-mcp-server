using Plane.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// MCP stdio transport uses stdout exclusively for JSON-RPC; redirect all logs to stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Configuration.Sources.Clear();
builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables();

var planeApiKey = builder.Configuration["PlaneApiKey"]
    ?? throw new InvalidOperationException("PlaneApiKey is not configured.");
var planeBaseUrl = builder.Configuration["BaseUrl"]
    ?? throw new InvalidOperationException("PlaneBaseUrl is not configured.");
var planeWorkspace = builder.Configuration["Workspace"]
    ?? throw new InvalidOperationException("PlaneWorkspace is not configured.");
var planeProjectId = builder.Configuration["ProjectId"]
    ?? throw new InvalidOperationException("PlaneProjectId is not configured.");

builder.Services.AddHttpClient();
builder.Services.AddSingleton(sp =>
    new PlaneApiService(
        sp.GetRequiredService<IHttpClientFactory>(),
        planeBaseUrl, planeWorkspace, planeProjectId, planeApiKey,
        sp.GetRequiredService<ILogger<PlaneApiService>>()));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly(typeof(PlaneTools).Assembly)
    .WithPromptsFromAssembly(typeof(PlanePrompts).Assembly)
    .WithResourcesFromAssembly(typeof(PlaneResources).Assembly);

await builder.Build().RunAsync();
