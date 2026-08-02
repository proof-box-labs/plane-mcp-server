using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Plane.Core;

var builder = Host.CreateApplicationBuilder(args);

// MCP stdio transport uses stdout exclusively for JSON-RPC; redirect all logs to stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Configuration.Sources.Clear();
builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables();

var planeOptions = new PlaneOptions
{
    ApiKey = builder.Configuration["PlaneApiKey"]
        ?? throw new InvalidOperationException("PlaneApiKey is not configured."),
    BaseUrl = builder.Configuration["BaseUrl"]
        ?? throw new InvalidOperationException("BaseUrl is not configured."),
    Workspace = builder.Configuration["Workspace"]
        ?? throw new InvalidOperationException("Workspace is not configured."),
    ProjectId = builder.Configuration["ProjectId"]
        ?? throw new InvalidOperationException("ProjectId is not configured."),
};

builder.Services.AddHttpClient();
builder.Services.AddSingleton(planeOptions);
builder.Services.AddSingleton<PlaneApiService>();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly(typeof(PlaneTools).Assembly)
    .WithPromptsFromAssembly(typeof(PlanePrompts).Assembly)
    .WithResourcesFromAssembly(typeof(PlaneResources).Assembly);

await builder.Build().RunAsync();
