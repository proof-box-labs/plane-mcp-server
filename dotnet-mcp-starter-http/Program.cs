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


builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
builder.Services.AddHttpClient();
builder.Services.AddSingleton(planeOptions);
builder.Services.AddSingleton<PlaneApiService>();
builder.Services
        .AddMcpServer()
        .WithHttpTransport(options =>
        {
            options.Stateless = true;
        })
        .WithToolsFromAssembly(typeof(PlaneTools).Assembly)
        .WithPromptsFromAssembly(typeof(PlanePrompts).Assembly)
        .WithResourcesFromAssembly(typeof(PlaneResources).Assembly);

var app = builder.Build();

app.UseCors();

// Auth — checked before every request
app.Use(async (ctx, next) =>
{
    // Skip auth for OPTIONS preflight and health check
    if (HttpMethods.IsOptions(ctx.Request.Method) || ctx.Request.Path == "/health")
    {
        await next();
        return;
    }

    var key = builder.Configuration["McpAccessKey"];
    if (!string.IsNullOrEmpty(key) && ctx.Request.Headers["X-MCP-Key"] != key)
    {
        ctx.Response.StatusCode = 401;
        return;
    }

    await next();
});

// Health check — used by Azure Container Apps to detect readiness
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// MCP endpoints: /mcp (stateless Streamable HTTP endpoint)
app.MapMcp("/mcp");
app.Run();