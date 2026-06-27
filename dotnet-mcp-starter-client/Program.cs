using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

// dotnet-mcp-starter-client
//
// A CI-style verifier: it boots the stdio MCP server as a child process,
// connects over stdio, lists every registered tool, and checks them against
// the set of tools we expect to be present. Exit code 0 means all expected
// tools were found; exit code 1 means one or more were missing (so a CI
// pipeline can `dotnet run --project dotnet-mcp-starter-client` and fail the
// build on a regression).

// The tools we require the server to register. Keep in sync with PlaneTools.
string[] expectedTools =
[
    "create_work_item",
    "update_work_item",
    "delete_work_item",
    "bulk_create_work_items",
    "auto_describe_work_item",
];

// Locate the stdio server project. Defaults to the sibling project in this
// solution; override with the first CLI argument if needed.
var serverProject = args.Length > 0
    ? args[0]
    : Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory,
        "..", "..", "..", "..",
        "dotnet-mcp-starter", "dotnet-mcp-starter.csproj"));

using var loggerFactory = LoggerFactory.Create(builder => builder
    .AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace)
    .SetMinimumLevel(LogLevel.Warning));
var logger = loggerFactory.CreateLogger("mcp-client");

Console.WriteLine($"Booting MCP server: {serverProject}");

// Boot the server via `dotnet run` and speak MCP over its stdio.
var transport = new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "dotnet-mcp-starter",
    Command = "dotnet",
    Arguments = ["run", "--project", serverProject],
});

await using var mcpClient = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);

var tools = await mcpClient.ListToolsAsync();

Console.WriteLine($"\nServer registered {tools.Count} tool(s):");
foreach (var tool in tools.OrderBy(t => t.Name, StringComparer.Ordinal))
{
    Console.WriteLine($"  - {tool.Name}: {tool.Description}");
}

// Verify every expected tool is present.
var actualNames = tools.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
var missing = expectedTools.Where(name => !actualNames.Contains(name)).ToArray();

Console.WriteLine();
if (missing.Length > 0)
{
    Console.Error.WriteLine($"FAIL: {missing.Length} expected tool(s) missing:");
    foreach (var name in missing)
    {
        Console.Error.WriteLine($"  - {name}");
    }
    return 1;
}

Console.WriteLine($"PASS: all {expectedTools.Length} expected tool(s) are registered.");
return 0;
