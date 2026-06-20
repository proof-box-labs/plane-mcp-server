using Plane.Core;

var builder = WebApplication.CreateBuilder(args);

var apiKey = builder.Configuration["PlaneApiKey"] ?? throw new InvalidOperationException("PlaneApiKey missing");
var baseUrl = builder.Configuration["BaseUrl"] ?? throw new InvalidOperationException("BaseUrl missing");
var ws = builder.Configuration["Workspace"] ?? throw new InvalidOperationException("Workspace missing");
var proj = builder.Configuration["ProjectId"] ?? throw new InvalidOperationException("ProjectId missing");

builder.Services.AddHttpClient();
builder.Services.AddSingleton(sp =>
    new PlaneApiService(
        sp.GetRequiredService<IHttpClientFactory>(),
        baseUrl, ws, proj, apiKey,
        sp.GetRequiredService<ILogger<PlaneApiService>>()));
builder.Services.AddMcpServer()
.WithHttpTransport()
.WithToolsFromAssembly();

var app = builder.Build();

// Simple bearer-key guard
app.Use(async (ctx, next) =>
{
    var key = builder.Configuration["McpAccessKey"];
    if (!string.IsNullOrEmpty(key) && ctx.Request.Headers["X-MCP-Key"] != key)
    { ctx.Response.StatusCode = 401; return; }
    await next();
});

app.MapMcp("/mcp");
app.Run();
