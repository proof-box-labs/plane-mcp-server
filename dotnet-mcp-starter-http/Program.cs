using System.Security.Cryptography;
using System.Text;
using Plane.Core;

var builder = WebApplication.CreateBuilder(args);

var planeOptions = new PlaneOptions
{
    ApiKey = builder.Configuration["PlaneApiKey"] ?? throw new InvalidOperationException("PlaneApiKey missing"),
    BaseUrl = builder.Configuration["BaseUrl"] ?? throw new InvalidOperationException("BaseUrl missing"),
    Workspace = builder.Configuration["Workspace"] ?? throw new InvalidOperationException("Workspace missing"),
    ProjectId = builder.Configuration["ProjectId"] ?? throw new InvalidOperationException("ProjectId missing"),
};

builder.Services.AddHttpClient();
builder.Services.AddSingleton(planeOptions);
builder.Services.AddSingleton<PlaneApiService>();
builder.Services.AddMcpServer()
.WithHttpTransport()
.WithToolsFromAssembly();

var app = builder.Build();

// Simple bearer-key guard; constant-time comparison to avoid timing side channels
var mcpAccessKeyBytes = builder.Configuration["McpAccessKey"] is { Length: > 0 } mcpAccessKey
    ? Encoding.UTF8.GetBytes(mcpAccessKey)
    : null;
if (mcpAccessKeyBytes is not null)
{
    app.Use(async (ctx, next) =>
    {
        var provided = Encoding.UTF8.GetBytes(ctx.Request.Headers["X-MCP-Key"].ToString());
        if (!CryptographicOperations.FixedTimeEquals(provided, mcpAccessKeyBytes))
        { ctx.Response.StatusCode = 401; return; }
        await next();
    });
}

app.MapMcp("/mcp");
app.Run();
