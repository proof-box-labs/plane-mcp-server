using Plane.Core;

var builder = WebApplication.CreateBuilder(args);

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
        .WithHttpTransport()
        .WithToolsFromAssembly(typeof(PlaneTools).Assembly)
        .WithPromptsFromAssembly(typeof(PlanePrompts).Assembly)
        .WithResourcesFromAssembly(typeof(PlaneResources).Assembly);

var app = builder.Build();

// Auth — checked before every request
app.Use(async (ctx, next) => {
    var key = builder.Configuration["McpAccessKey"];
    if (!string.IsNullOrEmpty(key) && ctx.Request.Headers["X-MCP-Key"] != key)
    { 
        ctx.Response.StatusCode = 401; return; 
    }
    await next();
});

// Health check — used by Azure Container Apps to detect readiness
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// MCP endpoints: /mcp/sse (client connects here) + /mcp/message (tool calls)
app.MapMcp("/mcp");
app.Run();