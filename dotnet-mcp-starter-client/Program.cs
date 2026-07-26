// ---------------------------------------------------------------------------
// Plane MCP Client
//
// A standalone MCP client for the Plane MCP server. No LLM involved — this
// demonstrates that any program can be a first-class MCP client.
//
// Modes:
//   dotnet run                          Interactive console (discover + REPL)
//   dotnet run -- --check               CI mode: verify the server exposes the
//                                       expected tools; exit 0 = pass, 1 = fail
//   dotnet run -- --server <path.dll>   Override the server assembly path
//
// The server is launched as a built assembly (`dotnet exec <server>.dll`), not
// `dotnet run` — no build step, no MSBuild output polluting the stdio channel.
// Build it first: dotnet build dotnet-mcp-starter/dotnet-mcp-starter.csproj
//
// Exit codes: 0 = success, 1 = verification failed, 2 = connection/startup error
// ---------------------------------------------------------------------------
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json;

#region Configuration
var checkMode = args.Contains("--check");
var serverAssembly = GetArgValue(args, "--server")
    ?? Environment.GetEnvironmentVariable("PLANE_MCP_SERVER_DLL")
    ?? FindServerAssembly();
if (serverAssembly is null)
{
    Console.Error.WriteLine($"error: could not locate {Server.AssemblyName}. Build the server first, then pass --server <path-to-dll> or set PLANE_MCP_SERVER_DLL.");
    return 2;
}
serverAssembly = Path.GetFullPath(serverAssembly); // the child process gets its own cwd
if (!File.Exists(serverAssembly))
{
    Console.Error.WriteLine($"error: server assembly not found: {serverAssembly}");
    return 2;
}
#endregion

#region The tools this client depends on. --check fails the build if any are missing.
string[] requiredTools =
[
    "create_work_item",
    "update_work_item",
    "delete_work_item",
    "bulk_create_work_items",
    "auto_describe_work_item",
];
#endregion

#region Logging
using var loggerFactory = LoggerFactory.Create(b => b
    .AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace)
    .AddFilter("ModelContextProtocol", LogLevel.Warning) // hide SDK chatter from the console UI
    .SetMinimumLevel(checkMode ? LogLevel.Warning : LogLevel.Information));
var log = loggerFactory.CreateLogger("PlaneMcpClient");
#endregion

#region Cancellation
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
#endregion

#region Connect to the server
McpClient client;
try
{
    log.LogInformation("Starting MCP server: dotnet exec {Assembly}", serverAssembly);
    using var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
    connectTimeout.CancelAfter(TimeSpan.FromSeconds(30));

    client = await McpClient.CreateAsync(
        new StdioClientTransport(new()
        {
            Name = "plane-mcp-server",
            Command = "dotnet",
            Arguments = ["exec", serverAssembly],
            // The server reads appsettings.json from its content root (the process
            // cwd), so run it from its own output folder.
            WorkingDirectory = Path.GetDirectoryName(serverAssembly),
            // The server logs to stderr only. Without this the messages are
            // discarded, and a startup failure (e.g. missing PlaneApiKey) surfaces
            // as a generic handshake error with no explanation.
            StandardErrorLines = line => Console.Error.WriteLine($"[server] {line}")
        }),
        loggerFactory: loggerFactory,
        cancellationToken: connectTimeout.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("error: cancelled or timed out while connecting to the server.");
    return 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: failed to start or handshake with the server: {ex.Message}");
    return 2;
}

await using (client)
{
    // ---- Discovery -----------------------------------------------------------
    var tools = await client.ListToolsAsync(cancellationToken: cts.Token);
    var prompts = await client.ListPromptsAsync(cancellationToken: cts.Token);
    var resources = await client.ListResourcesAsync(cancellationToken: cts.Token);

    // ---- --check: CI gate ----------------------------------------------------
    if (checkMode)
    {
        var registered = tools.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = requiredTools.Where(t => !registered.Contains(t)).ToList();

        Console.WriteLine($"Server:    {client.ServerInfo.Name} v{client.ServerInfo.Version}");
        Console.WriteLine($"Tools:     {tools.Count} registered, {requiredTools.Length} required");
        Console.WriteLine($"Prompts:   {prompts.Count}");
        Console.WriteLine($"Resources: {resources.Count}");

        if (missing.Count > 0)
        {
            Console.WriteLine($"FAIL — missing tools: {string.Join(", ", missing)}");
            return 1;
        }

        Console.WriteLine("PASS — all required tools are registered.");
        return 0;
    }

    // ---- Interactive console ---------------------------------------------------
    Console.WriteLine();
    Console.WriteLine($"Connected to {client.ServerInfo.Name} v{client.ServerInfo.Version}");
    Console.WriteLine($"  {tools.Count} tools, {resources.Count} resources, {prompts.Count} prompts");
    PrintHelp();

    while (!cts.IsCancellationRequested)
    {
        Console.Write("plane> ");
        var line = Console.ReadLine();
        if (line is null) break; // EOF (Ctrl+Z / piped input exhausted)

        var input = line.Trim().TrimStart('\uFEFF'); // BOM: PowerShell pipes prepend one to the first line
        if (input.Length == 0) continue;

        var command = input.Split(' ', 2)[0].ToLowerInvariant();
        var argument = input.Length > command.Length ? input[command.Length..].Trim() : "";

        try
        {
            switch (command)
            {
                case "help":
                    PrintHelp();
                    break;

                case "tools":
                    foreach (var t in tools)
                        Console.WriteLine($"  {t.Name,-28} {t.Description}");
                    break;

                case "resources":
                    foreach (var r in resources)
                        Console.WriteLine($"  {r.Uri,-28} {r.Name}");
                    break;

                case "prompts":
                    foreach (var p in prompts)
                        Console.WriteLine($"  {p.Name,-28} {p.Description}");
                    break;

                case "states":
                    PrintJson(await ReadResourceText(client, "plane://states", cts.Token));
                    break;

                case "items":
                    PrintJson(await ReadResourceText(client, "plane://work-items", cts.Token));
                    break;

                case "item" when argument.Length > 0:
                    PrintJson(await ReadResourceText(client, $"plane://work-items/{argument}", cts.Token));
                    break;

                case "item":
                    Console.WriteLine("usage: item <id>");
                    break;

                case "create" when argument.Length > 0:
                    await CreateWorkItem(client, argument, cts.Token);
                    break;

                case "create":
                    Console.WriteLine("usage: create <title>");
                    break;

                case "bulk" when argument.Length > 0:
                    await BulkCreateWorkItems(client, argument, cts.Token);
                    break;

                case "bulk":
                    Console.WriteLine("usage: bulk <title1>, <title2>, ...");
                    break;

                case "bug" when argument.Contains('|'):
                {
                    var parts = argument.Split('|', 2);
                    var prompt = await client.GetPromptAsync("create_bug",
                        new Dictionary<string, object?> { ["title"] = parts[0].Trim(), ["steps"] = parts[1].Trim() },
                        cancellationToken: cts.Token);
                    foreach (var m in prompt.Messages)
                        Console.WriteLine((m.Content as TextContentBlock)?.Text);
                    break;
                }

                case "bug":
                    Console.WriteLine("usage: bug <title> | <steps>");
                    break;

                case "standup":
                {
                    var prompt = await client.GetPromptAsync("sprint_standup", cancellationToken: cts.Token);
                    foreach (var m in prompt.Messages)
                        Console.WriteLine((m.Content as TextContentBlock)?.Text);
                    break;
                }

                case "quit" or "exit":
                    return 0;

                default:
                    Console.WriteLine("Unrecognized command — type 'help'.");
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            break;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
        }
    }

    Console.WriteLine("Goodbye.");
    return 0;
}
#endregion

# region Helpers
static void PrintHelp()
{
    Console.WriteLine("""

        Commands:
          tools                      List the server's tools
          resources                  List the server's resources
          prompts                    List the server's prompts
          states                     Show project states        (plane://states)
          items                      Show all work items        (plane://work-items)
          item <id>                  Show one work item         (plane://work-items/{id})
          create <title>             Create a work item (guided: description + state)
          bulk <t1>, <t2>, ...       Bulk-create work items with live progress
          bug <title> | <steps>      Run the create_bug prompt
          standup                    Run the sprint_standup prompt
          help                       Show this help
          quit                       Exit

        Note: auto_describe_work_item is not callable from this console — it uses
        MCP sampling, which needs an LLM-capable client (e.g. Claude, VS Code).
        """);
}

// Prints a tool result: errors to stderr, JSON pretty-printed, plain text as-is.
static void PrintToolResult(CallToolResult result)
{
    var text = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(c => c.Text));
    if (result.IsError == true)
        Console.Error.WriteLine($"error: {text}");
    else
        PrintJson(text);
}

// Pretty-prints JSON; falls back to raw text if the payload isn't JSON.
static void PrintJson(string text)
{
    try
    {
        using var doc = JsonDocument.Parse(text);
        Console.WriteLine(JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (JsonException)
    {
        Console.WriteLine(text);
    }
}

# region MCP helpers
// Reads a text resource and returns its combined text content.
static async Task<string> ReadResourceText(McpClient client, string uri, CancellationToken ct)
{
    var result = await client.ReadResourceAsync(uri, cancellationToken: ct);
    return string.Join("\n", result.Contents.OfType<TextResourceContents>().Select(c => c.Text));
}

// Lists the project states and asks the user to pick one; null if unrecognized.
static async Task<string?> PromptForStateId(McpClient client, CancellationToken ct)
{
    var statesJson = await ReadResourceText(client, "plane://states", ct);
    using var doc = JsonDocument.Parse(statesJson);
    var states = doc.RootElement.EnumerateArray()
        .Select(s => (Id: s.GetProperty("id").GetString()!, Name: s.GetProperty("name").GetString()!))
        .ToList();

    Console.WriteLine($"  states: {string.Join(", ", states.Select(s => s.Name))}");
    Console.Write("  state: ");
    var stateName = Console.ReadLine()?.Trim() ?? "";
    var state = states.FirstOrDefault(s => s.Name.Equals(stateName, StringComparison.OrdinalIgnoreCase));
    if (state.Id is null)
        Console.Error.WriteLine($"error: unknown state '{stateName}'.");
    return state.Id;
}

// Guided create: resolve the state ID from plane://states by name, then call the tool.
static async Task CreateWorkItem(McpClient client, string title, CancellationToken ct)
{
    Console.Write("  description: ");
    var description = Console.ReadLine()?.Trim() ?? "";

    var stateId = await PromptForStateId(client, ct);
    if (stateId is null) return;

    var result = await client.CallToolAsync("create_work_item",
        new Dictionary<string, object?> { ["name"] = title, ["description"] = description, ["stateId"] = stateId },
        cancellationToken: ct);
    PrintToolResult(result);
}

// Bulk create with live progress — the server sends notifications/progress after
// each item, which the SDK surfaces through IProgress<ProgressNotificationValue>.
static async Task BulkCreateWorkItems(McpClient client, string names, CancellationToken ct)
{
    var stateId = await PromptForStateId(client, ct);
    if (stateId is null) return;

    var progress = new Progress<ProgressNotificationValue>(p =>
        Console.WriteLine($"  progress: {p.Progress:0}{(p.Total is { } total ? $"/{total:0}" : "")}{(string.IsNullOrEmpty(p.Message) ? "" : $" — {p.Message}")}"));

    var result = await client.CallToolAsync("bulk_create_work_items",
        new Dictionary<string, object?> { ["names"] = names, ["stateId"] = stateId },
        progress: progress,
        cancellationToken: ct);
    PrintToolResult(result);
}
#endregion

static string? GetArgValue(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    if (i < 0 || i + 1 >= args.Length) return null;
    var value = args[i + 1];
    return value.StartsWith("--") ? null : value; // "--server --check" is a missing value, not a path
}

// Walks up from the client's own location (and the current directory, for CI
// checkouts) looking for a built server assembly, so the client works from the
// repo root, the client folder, or its bin folder alike. Debug and Release are
// both searched; whichever was built most recently wins.
static string? FindServerAssembly()
{
    string[] roots = [AppContext.BaseDirectory, Environment.CurrentDirectory];

    return roots
        .SelectMany(EnumerateAncestors)
        .SelectMany(dir => new[] { "Debug", "Release" }
            .Select(cfg => Path.Combine(dir, Server.ProjectFolder, "bin", cfg, Server.TargetFramework, Server.AssemblyName)))
        .Where(File.Exists)
        .OrderByDescending(File.GetLastWriteTimeUtc)
        .FirstOrDefault();

    static IEnumerable<string> EnumerateAncestors(string start)
    {
        for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            yield return dir.FullName;
    }
}

// Where the stdio server's build output lives, relative to any repo directory.
file static class Server
{
    public const string ProjectFolder = "dotnet-mcp-starter";
    public const string TargetFramework = "net10.0";
    public const string AssemblyName = "dotnet-mcp-starter.dll";
}
#endregion
