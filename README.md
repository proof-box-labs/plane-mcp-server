# dotnet-mcp-starter

A minimal .NET 10 [Model Context Protocol (MCP)](https://modelcontextprotocol.io) server that connects Claude (and any other MCP-compatible client) to the [Plane](https://plane.so) project management API.

Once registered, you can tell Claude things like:

> "Create a work item called 'Fix login bug' with a detailed description and put it in the Backlog."

---

## Table of Contents

- [Prerequisites](#prerequisites)
- [Project Structure](#project-structure)
- [Configuration](#configuration)
- [Build & Run](#build--run)
- [MCP Capabilities](#mcp-capabilities)
- [Testing with MCP Inspector](#testing-with-mcp-inspector)
- [Register in VS Code](#register-in-vs-code)
- [Register in Claude Code](#register-in-claude-code)
- [Register in Claude Desktop](#register-in-claude-desktop)
- [Use from Semantic Kernel](#use-from-semantic-kernel)
- [Logging](#logging)
- [How It Works](#how-it-works)
- [MCP Server Builder API](#mcp-server-builder-api)

---

## Prerequisites

| Requirement | Version |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 or later |
| [Node.js](https://nodejs.org) *(for MCP Inspector)* | 18 or later |
| A [Plane](https://plane.so) account | Cloud or self-hosted |

---

## Project Structure

```
dotnet-mcp-starter/
├── dotnet-mcp-starter/             # stdio transport host
│   ├── Program.cs                  # Host bootstrap, DI wiring, MCP server init
│   ├── appsettings.json            # Non-secret config (BaseUrl, Workspace, ProjectId)
│   └── dotnet-mcp-starter.csproj
├── dotnet-mcp-starter-http/        # HTTP transport host (ASP.NET Core)
│   ├── Program.cs                  # WebApplication bootstrap, serves /mcp
│   ├── appsettings.json
│   └── dotnet-mcp-starter-http.csproj
├── Plane.Core/                     # Shared library — all MCP surface area
│   ├── PlaneApiService.cs          # HTTP client wrapper for Plane REST API
│   ├── PlaneTools.cs               # MCP tools  — write operations (create, update, delete)
│   ├── PlaneResources.cs           # MCP resources — read-only data exposed by URI
│   ├── PlanePrompts.cs             # MCP prompts  — reusable instruction templates
│   └── Plane.Core.csproj
└── .vscode/
    └── mcp.json                    # VS Code MCP client registration
```

---

## Configuration

### 1. `appsettings.json`

Edit this file with your Plane workspace details:

```json
{
    "BaseUrl": "https://api.plane.so/",
    "Workspace": "your-workspace-slug",
    "ProjectId": "your-project-uuid"
}
```

- **Workspace**: the slug from your Plane URL — e.g., `https://app.plane.so/your-workspace-slug/`
- **ProjectId**: find it in Plane under **Settings → General** for your project

### 2. API Key (user secrets)

The Plane API key is stored in .NET user secrets so it never lands in source control:

```bash
dotnet user-secrets init --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
dotnet user-secrets set "PlaneApiKey" "your-plane-api-key" --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
```

Generate your API key in Plane at **Profile → API Tokens**.

To verify the secret is stored:

```bash
dotnet user-secrets list --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
```

> **Environment variable alternative**: set `PlaneApiKey` as an environment variable instead of using user secrets. Environment variables take precedence.

---

## Build & Run

```bash
# Restore packages and build
dotnet build

# Run the MCP server (stdio mode — for direct client use)
dotnet run --project dotnet-mcp-starter/dotnet-mcp-starter.csproj

# Run the HTTP MCP server (listens on http://localhost:5124)
dotnet run --project dotnet-mcp-starter-http/dotnet-mcp-starter-http.csproj
```

When running in stdio mode the process stays alive, waiting for MCP JSON-RPC messages on stdin. stdout is reserved exclusively for protocol messages; all application logs go to stderr.

The HTTP server exposes the same tools, resources, and prompts at `/mcp`. It optionally enforces an `X-MCP-Key` header if `McpAccessKey` is set in config.

---

## MCP Capabilities

### Tools
Write operations — Claude calls these autonomously when the user asks it to act.

| Tool | Description |
|---|---|
| `CreateWorkItem` | Creates a new work item with a `name`, `description`, and `stateId` |
| `BulkCreateWorkItems` | Creates several work items from a comma-separated list, reporting progress after each |
| `AutoDescribeWorkItem` | Creates a work item whose description is AI-generated via sampling (the server asks the client's LLM to write it) |
| `UpdateWorkItem` | Updates a work item's `name`, `description`, and/or `state` by ID |
| `DeleteWorkItem` | Deletes a work item by ID |

#### `CreateWorkItem` parameters

| Parameter | Type | Description |
|---|---|---|
| `name` | string | Short title for the work item |
| `description` | string | Detailed description; include acceptance criteria where applicable |
| `stateId` | string | UUID of the target state — read from `plane://states` resource |

#### `UpdateWorkItem` parameters

| Parameter | Type | Description |
|---|---|---|
| `id` | string | Work item ID to update |
| `stateId` | string *(optional)* | New state UUID |
| `name` | string *(optional)* | New title |
| `description` | string *(optional)* | New description |

---

### Resources
Read-only data exposed by URI — clients fetch these to give Claude context.

| URI | Description |
|---|---|
| `plane://states` | All workflow states for the project (Backlog, Todo, In Progress, Done, …) |
| `plane://work-items` | All work items in the project |
| `plane://work-items/{id}` | A single work item by ID |

---

### Prompts
Reusable instruction templates users can invoke by name from the MCP client.

| Prompt | Parameters | Description |
|---|---|---|
| `CreateBug` | `title`, `steps` | Looks up the "Bug" state automatically, then returns an instruction to create the work item |
| `SprintStandup` | *(none)* | Reads all work items and returns a bullet-point summary of in-progress/in-review items |

---

## Testing with MCP Inspector

[MCP Inspector](https://github.com/modelcontextprotocol/inspector) is a browser-based tool for interactively calling MCP server tools without a full client like Claude.

### Install and launch

```bash
npx @modelcontextprotocol/inspector dotnet run --project "dotnet-mcp-starter/dotnet-mcp-starter.csproj"
```

This starts the Inspector UI (usually at `http://localhost:5173`) and spawns the MCP server as a child process connected via stdio.

### Using the Inspector

1. Open `http://localhost:5173` in your browser.
2. The **Resources** tab lists `plane://states`, `plane://work-items`, and `plane://work-items/{id}`.
3. Fetch `plane://states` to get valid state IDs, then copy one.
4. The **Tools** tab lists `CreateWorkItem`, `BulkCreateWorkItems`, `AutoDescribeWorkItem`, `UpdateWorkItem`, and `DeleteWorkItem`.
5. Click **`CreateWorkItem`**, fill in `name`, `description`, and paste the `stateId`, then **Run Tool**.
6. Verify the new item appears in your Plane project board.

### Troubleshooting Inspector

| Problem | Likely cause | Fix |
|---|---|---|
| "spawn error" on launch | Project path has spaces | Wrap the path in quotes as shown above |
| Tools list is empty | Build error or missing config | Run `dotnet build` first; check `dotnet user-secrets list` |
| 401 from Plane API | Invalid or missing API key | Re-run `dotnet user-secrets set "PlaneApiKey" "..."` |
| Inspector port conflict | Port 5173 in use | Pass `--port 5174` after `npx @modelcontextprotocol/inspector` |

---

## Register in VS Code

VS Code with the [GitHub Copilot extension](https://marketplace.visualstudio.com/items?itemName=GitHub.copilot) (v1.99+) or the [Claude for VS Code extension](https://marketplace.visualstudio.com/items?itemName=Anthropic.claude-code) supports MCP servers via a workspace-level config file.

A `.vscode/mcp.json` is already included in this repo:

```json
{
  "servers": {
    "plane-mcp-server": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "dotnet-mcp-starter/dotnet-mcp-starter.csproj"]
    }
  }
}
```

**Steps:**

1. Open the workspace in VS Code.
2. Open the Command Palette (`Ctrl+Shift+P`) and run **"MCP: List Servers"** — `plane-mcp-server` should appear with a green status indicator.
3. In a Copilot Chat or Claude chat window, the Plane tools and resources are now available.

> **Tip**: If tools don't appear after a code change, run **"MCP: Restart Server"** from the Command Palette to pick up the new build.

---

## Register in Claude Code

Claude Code (the CLI / desktop app) supports MCP servers at **three scopes**. A scope answers two questions: *where is the config stored?* and *who gets the server?*

| Scope | Stored in | Available to |
|---|---|---|
| **local** *(default)* | `~/.claude.json`, under a key for this project's path | Only you, and only when working in this repo |
| **project** | `.mcp.json` at the repo root (checked into git) | Everyone who clones the repo |
| **user** | `~/.claude.json`, top-level `mcpServers` | Only you, but in **every** project on your machine |

### How this repo is registered

This repo uses **project scope** — the `.mcp.json` at the root:

```json
{
  "mcpServers": {
    "plane-mcp-server": {
      "command": "dotnet",
      "args": ["exec", "dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll"]
    }
  }
}
```

Claude Code spawns this command as a child process and speaks MCP JSON-RPC over its stdin/stdout (which is why the stdio host must never write logs to stdout). Because project-scoped servers arrive with the repo rather than from your own config, Claude Code asks you to **approve** them once per project before starting them. Relative paths in `.mcp.json` resolve against the repo root, so the config works for every clone — but it requires a Release build to exist (`dotnet build -c Release`).

### The three scopes in detail

**local** — the default when you run `claude mcp add` with no `--scope` flag. The entry is written to `~/.claude.json` under `"projects" → "<this repo's absolute path>" → "mcpServers"`. It is private to your machine (never committed) *and* tied to this one directory — open a different repo and the server isn't there. Use it for experiments, or for servers whose command line contains machine-specific paths or secrets you don't want in git.

#### Where `~/.claude.json` actually is

`~` is your home directory, so the real file on disk is:

| OS | Path |
|---|---|
| Windows | `C:\Users\<you>\.claude.json` |
| macOS / Linux | `/home/<you>/.claude.json` or `/Users/<you>/.claude.json` |

It is a **single file for everything** — user scope, local scope for every project you've ever opened, and project-server approvals all live in it. There is no per-project folder on disk; projects are just JSON keys (absolute paths with forward slashes):

```json
{
  "mcpServers": {
    // ← USER scope: servers here are available in every project
  },
  "projects": {
    "F:/Projects/proof-box/AI-DataScience/dotnet-mcp-starter": {
      "mcpServers": {
        // ← LOCAL scope: servers here exist only for this repo
      },
      "enabledMcpjsonServers": [],   // .mcp.json servers you approved
      "disabledMcpjsonServers": []   // .mcp.json servers you rejected
      // ...other per-project state (history, settings, ...)
    },
    "F:/Projects/some-other-repo": { "mcpServers": { } }
  }
}
```

Note this repo's project-scope server (`.mcp.json`) never appears in `"mcpServers"` above — only your one-time approval of it is recorded, in `enabledMcpjsonServers`.

**project** — written to `.mcp.json` in the repo root, intended to be committed. Use it for servers the whole team should share (like this one). No secrets in this file — this project keeps the Plane API key in .NET user secrets instead.

**user** — written to the top-level `"mcpServers"` in `~/.claude.json`. Follows you into every project. Use it for general-purpose servers you always want (a filesystem server, a browser tool, etc.), not for project-specific ones like this.

**Precedence**: if the same server name exists in multiple scopes, **local wins over project, which wins over user**.

### Managing servers with the `claude mcp` CLI

You don't need to edit any JSON by hand — all three scopes are managed by the same command, differing only in `--scope`:

```bash
# local (default — no --scope needed)
claude mcp add plane-mcp-server -- dotnet exec dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll

# project (writes .mcp.json — equivalent to the file already in this repo)
claude mcp add --scope project plane-mcp-server -- dotnet exec dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll

# user (available in all your projects)
claude mcp add --scope user plane-mcp-server -- dotnet exec F:/path/to/repo/dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll
```

> Everything after `--` is the server's launch command. For **user** scope always use an **absolute** path — the server may be started from any working directory.

Other useful commands:

```bash
claude mcp list                        # all registered servers + connection status
claude mcp get plane-mcp-server        # details for one server
claude mcp remove plane-mcp-server     # remove (add --scope to target a specific scope)
claude /mcp                            # inside a session: status, approve/reset project servers
```

The HTTP host can be registered too, using a transport type instead of a command:

```bash
claude mcp add --transport http plane-mcp-http http://localhost:5124/mcp
```

### What Claude Code does with the server

Once connected, each MCP capability surfaces differently inside Claude Code:

- **Tools** appear as `mcp__plane-mcp-server__create_work_item`, `..._update_work_item`, etc. (C# method names are converted to snake_case) and are called autonomously.
- **Resources** (`plane://states`, …) are readable via Claude Code's built-in resource tools and as `@plane-mcp-server:plane://states` mentions.
- **Prompts** become slash commands: `/mcp__plane-mcp-server__create_bug`.
- **Sampling** (`AutoDescribeWorkItem`'s `SampleAsync`) is supported — Claude Code answers the server's `sampling/createMessage` request with its own model.

---

## Register in Claude Desktop

[Claude Desktop](https://claude.ai/download) reads MCP server definitions from a JSON config file.

### Locate the config file

| OS | Path |
|---|---|
| Windows | `%APPDATA%\Claude\claude_desktop_config.json` |
| macOS | `~/Library/Application Support/Claude/claude_desktop_config.json` |

### Add the server entry

Open the file (create it if it doesn't exist) and add the following inside the `"mcpServers"` object:

```json
{
    "mcpServers": {
        "plane-mcp-server": {
            "command": "dotnet",
            "args": [
                "run",
                "--project",
                "C:\\path\\to\\dotnet-mcp-starter\\dotnet-mcp-starter.csproj"
            ]
        }
    }
}
```

Replace `C:\\path\\to\\dotnet-mcp-starter` with the actual path on your machine (use double backslashes on Windows).

**Steps:**

1. Save the config file.
2. Fully quit and relaunch Claude Desktop.
3. Open a new conversation. Click the **tools icon** (hammer) in the message bar — you should see the Plane tools listed under `plane-mcp-server`.
4. Claude will automatically invoke tools and read resources when your prompt calls for Plane interactions.

### Faster startup with `dotnet publish`

`dotnet run` recompiles on every launch, which adds a few seconds. For a snappier experience publish a self-contained binary and point the config at the exe:

```bash
dotnet publish dotnet-mcp-starter/dotnet-mcp-starter.csproj -c Release -o ./publish
```

Then use the published executable in your config:

```json
{
    "mcpServers": {
        "plane-mcp-server": {
            "command": "C:\\path\\to\\dotnet-mcp-starter\\publish\\dotnet-mcp-starter.exe"
        }
    }
}
```

---

## Use from Semantic Kernel

[Semantic Kernel](https://learn.microsoft.com/semantic-kernel/) can consume this server as an MCP client and expose every tool as a native `KernelFunction`. Because MCP tools become `KernelFunction`s, the kernel's automatic function-calling loop can invoke `CreateWorkItem`, `UpdateWorkItem`, and the rest on its own — no manual tool dispatch.

Add the `Microsoft.SemanticKernel` and `ModelContextProtocol` NuGet packages, then connect to the HTTP host's SSE endpoint, import the tools, and prompt the kernel:

```csharp
// nuget: Microsoft.SemanticKernel + ModelContextProtocol
var mcpClient = await McpClientFactory.CreateAsync(
    new SseClientTransport(new() {
        Endpoint = new Uri("https://plane-mcp-http.azurecontainerapps.io/mcp/sse"),
        AdditionalHeaders = new { X_MCP_Key = "your-access-key" }
    }));

// Convert every MCP tool into a Semantic Kernel KernelFunction — one line
var tools = await mcpClient.ListToolsAsync();
var plugin = KernelPluginFactory.CreateFromFunctions("Plane",
    tools.Select(t => t.AsKernelFunction()));

var kernel = Kernel.CreateBuilder()
    .AddAzureOpenAIChatCompletion("gpt-4o", endpoint, apiKey)
    .Build();
kernel.Plugins.Add(plugin);

// Now the kernel agent can call your Plane tools autonomously
var response = await kernel.InvokePromptAsync(
    "Create a bug called 'Checkout crash on iOS 17' in the backlog.");
```

- **`Endpoint`** points at the [HTTP transport host](#build--run)'s `/mcp/sse` route — use the deployed URL above, or `http://localhost:5124/mcp/sse` when running locally.
- **`X_MCP_Key`** supplies the `X-MCP-Key` header the HTTP host enforces when `McpAccessKey` is set in config (see [Configuration](#configuration)). Drop it if no access key is configured.
- **`AsKernelFunction()`** wraps each MCP tool's name, description, and `InputSchema` so the kernel's planner can call it like any other function.

---

## Logging

All components use `Microsoft.Extensions.Logging` (the same API as any .NET app). Logs are always written to **stderr** — never stdout — so the stdio JSON-RPC channel stays clean.

| Component | Logger type | What's logged |
|---|---|---|
| `PlaneApiService` | `ILogger<PlaneApiService>` (constructor) | `Debug`: request URLs, response sizes. `Information`: write operations, pagination totals. |
| `PlaneTools` | `ILogger<PlaneTools>` (method param) | `Information`: tool called / succeeded. `Error`: caught exceptions. |
| `PlaneResources` | `ILogger<PlaneResources>` (method param) | `Debug`: resource requested, item count returned. |
| `PlanePrompts` | `ILogger<PlanePrompts>` (method param) | `Information`: prompt invoked, result. `Warning`: expected state not found. |

> `PlaneResources` and `PlanePrompts` are declared as **non-static** classes (their methods stay `static`) specifically so they can take `ILogger<T>` as a method parameter. The bare non-generic `ILogger` is **not** registered in the DI container, so injecting it directly throws *"No service for type 'ILogger' has been registered"* when the tool/resource is invoked — and a `static` class cannot be used as the `ILogger<T>` type argument (CS0718). Dropping `static` from the class resolves both.

**Where to see logs:**

- **MCP Inspector** — stderr panel in the Inspector UI
- **VS Code** — Output panel → select `plane-mcp-server`
- **Terminal** — `dotnet run` prints stderr inline; redirect with `dotnet run 2>server.log`

---

## How It Works

```
Claude / VS Code / Inspector
        │
        ├── JSON-RPC over stdio  →  dotnet-mcp-starter/Program.cs
        └── HTTP POST /mcp       →  dotnet-mcp-starter-http/Program.cs
                │
                │  WithToolsFromAssembly() discovers Plane.Core at startup
                ▼
        ├── PlaneTools.cs     [McpServerTool]     — write operations
        ├── PlaneResources.cs [McpServerResource] — read by URI
        └── PlanePrompts.cs   [McpServerPrompt]   — instruction templates
                │
                │  DI injects PlaneApiService + ILogger automatically
                ▼
  PlaneApiService.cs  ── HTTP calls to https://api.plane.so
                            authenticated via X-API-Key header
                ▼
  Plane REST API
```

`WithToolsFromAssembly()` scans the assembly at startup and registers all classes annotated with `[McpServerToolType]`, `[McpServerResourceType]`, or `[McpServerPromptType]`. Method parameters registered in the DI container (like `PlaneApiService` and `ILogger`) are injected automatically; the remaining parameters are filled by the MCP client call arguments.

In the stdio host, `AddConsole` is configured with `LogToStandardErrorThreshold = LogLevel.Trace` so all logs go to stderr and the JSON-RPC channel on stdout stays clean.

---

## MCP Server Builder API

`AddMcpServer()` returns an `IMcpServerBuilder`. Below are all the major fluent methods available beyond the three used in this project.

---

### Targeted registration

Register individual classes instead of scanning the whole assembly. Useful when multiple assemblies are involved or you want explicit control over what gets exposed.

```csharp
// Program.cs (stdio host)
var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddSingleton<PlaneApiService>()
    .AddMcpServer()
    .WithTools<PlaneTools>()          // only this one tools class
    .WithResources<PlaneResources>()  // only this one resources class
    .WithPrompts<PlanePrompts>();     // only this one prompts class

await builder.Build().RunAsync();
```

Contrast with the assembly-scan approach used in this project's `Program.cs`:

```csharp
// discovers every [McpServerToolType], [McpServerResourceType],
// [McpServerPromptType] in Plane.Core at startup
var coreAssembly = typeof(PlaneApiService).Assembly;

builder.Services
    .AddMcpServer()
    .WithToolsFromAssembly(coreAssembly)
    .WithResourcesFromAssembly(coreAssembly)
    .WithPromptsFromAssembly(coreAssembly);
```

---

### Low-level protocol handlers

Bypass the attribute system entirely and handle MCP protocol requests manually. Use this when tools are dynamic — for example, generated at runtime from a database schema or a config file.

#### `ctx` and `ct` — what they are

Every handler receives the same two parameters:

| Parameter | Type | What it holds |
|---|---|---|
| `ctx` | `RequestContext<TParams>` | The full MCP request — `ctx.Params` carries the typed payload, `ctx.Server` is the live `IMcpServer` (use it to push notifications), `ctx.Services` is the DI service provider for resolving scoped dependencies mid-handler. |
| `ct` | `CancellationToken` | Fires when the client disconnects or the host is shutting down. Pass it to every async call so work is cancelled cleanly rather than running to completion after the client is gone. |

`ctx.Params` is typed per handler — `ListToolsRequestParams` for `WithListToolsHandler`, `CallToolRequestParams` for `WithCallToolHandler`, etc. The most useful properties per handler:

| Handler | Key `ctx.Params` properties |
|---|---|
| `WithListToolsHandler` | `Cursor` — opaque pagination cursor for large tool lists |
| `WithCallToolHandler` | `Name` — tool name; `Arguments` — `IDictionary<string, JsonElement>` of caller-supplied values |
| `WithReadResourceHandler` | `Uri` — the resource URI the client wants to read |
| `WithGetPromptHandler` | `Name` — prompt name; `Arguments` — `IDictionary<string, string>` |

#### `InputSchema` — the JSON Schema object

`Tool.InputSchema` is a `JsonElement` that describes the tool's parameters using [JSON Schema draft-07](https://json-schema.org/draft-07/json-schema-release-notes). The MCP client (Claude, Inspector, etc.) uses it to validate arguments before calling the tool and to render a form in the UI.

Minimal schema for a tool with two required string parameters and one optional enum:

```json
{
  "type": "object",
  "properties": {
    "name": {
      "type": "string",
      "description": "Short title for the work item"
    },
    "description": {
      "type": "string",
      "description": "Detailed description; include acceptance criteria"
    },
    "priority": {
      "type": "string",
      "enum": ["low", "medium", "high"],
      "description": "Priority level (defaults to medium)",
      "default": "medium"
    }
  },
  "required": ["name", "description"]
}
```

In C# you build this as a `JsonElement` from a raw JSON string:

```csharp
private static readonly JsonElement CreateWorkItemSchema =
    JsonDocument.Parse("""
    {
      "type": "object",
      "properties": {
        "name":        { "type": "string", "description": "Short title" },
        "description": { "type": "string", "description": "Detailed description" },
        "stateId":     { "type": "string", "description": "UUID from plane://states" },
        "priority": {
          "type": "string",
          "enum": ["low", "medium", "high"],
          "default": "medium"
        }
      },
      "required": ["name", "description", "stateId"]
    }
    """).RootElement.Clone();  // Clone so the JsonDocument can be disposed
```

#### Full end-to-end example

This shows how a value travels from `InputSchema` → Claude → `args` in one place.

```csharp
// ── 1. Define tools with their schemas ──────────────────────────────────────
// The schema tells Claude what arguments to collect from the user's message.
// Claude reads "find pending orders, limit 5" and fills the arguments itself.

var tools = new List<Tool>
{
    new Tool
    {
        Name        = "get_users",
        Description = "Returns all users. No arguments needed.",
        InputSchema = JsonDocument.Parse("""
            { "type": "object", "properties": {} }
            """).RootElement.Clone()
    },
    new Tool
    {
        Name        = "get_orders",
        Description = "Returns orders filtered by status and optionally capped at a limit.",
        InputSchema = JsonDocument.Parse("""
            {
              "type": "object",
              "properties": {
                "status": {
                  "type": "string",
                  "enum": ["pending", "shipped", "delivered"],
                  "description": "Filter orders by this status"
                },
                "limit": {
                  "type": "integer",
                  "description": "Max number of orders to return",
                  "default": 20
                }
              },
              "required": ["status"]
            }
            """).RootElement.Clone()
    }
};

// ── 2. Register handlers ─────────────────────────────────────────────────────
builder.Services
    .AddMcpServer()
    .WithListToolsHandler(async (ctx, ct) =>
    {
        // ctx.Params.Cursor can be used for paginated tool lists
        return new ListToolsResult { Tools = tools };
    })
    .WithCallToolHandler(async (ctx, ct) =>
    {
        var toolName = ctx.Params?.Name
            ?? throw new McpException("Tool name is required");

        // Claude (or Inspector) read the InputSchema and built this dictionary.
        // For "get_orders" it looks like: { "status": "pending", "limit": 5 }
        var args = ctx.Params?.Arguments ?? new Dictionary<string, JsonElement>();

        var text = toolName switch
        {
            // get_users: no args, nothing to extract
            "get_users" => JsonSerializer.Serialize(
                await orderService.GetUsersAsync(ct)),

            // get_orders: pull "status" (required) and "limit" (optional)
            "get_orders" => JsonSerializer.Serialize(
                await orderService.GetOrdersAsync(
                    // required — safe to index directly because schema marks it required
                    status: args["status"].GetString()!,

                    // optional — TryGetValue so a missing key doesn't throw
                    limit: args.TryGetValue("limit", out var lim)
                        ? lim.GetInt32()
                        : 20,
                    ct)),

            _ => throw new McpException($"Unknown tool: {toolName}")
        };

        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = text }]
        };
    });

// ── 3. The service method receiving the extracted values ─────────────────────
public class OrderService
{
    public Task<List<Order>> GetOrdersAsync(string status, int limit, CancellationToken ct)
    {
        // "status" and "limit" came straight out of args["status"] / args["limit"]
        return db.Orders
            .Where(o => o.Status == status)
            .Take(limit)
            .ToListAsync(ct);
    }
}
```

**How the argument values get there** — you never set `args` manually:

```
User says:   "show me the first 5 pending orders"
                 │
                 ▼
Claude reads InputSchema for "get_orders":
  "status" is required, enum: pending/shipped/delivered  →  picks "pending"
  "limit"  is optional, integer                          →  picks 5
                 │
                 ▼
MCP call:    { "name": "get_orders", "arguments": { "status": "pending", "limit": 5 } }
                 │
                 ▼
Handler:     args["status"].GetString()  →  "pending"
             args["limit"].GetInt32()    →  5
                 │
                 ▼
Service:     WHERE Status = 'pending' TAKE 5
```

The same pattern covers prompts and resources — each pair handles list + read:

```csharp
.WithListPromptsHandler(async (ctx, ct) => { /* return ListPromptsResult */ })
.WithGetPromptHandler(async (ctx, ct)   => { /* return GetPromptResult   */ })

.WithListResourcesHandler(async (ctx, ct)  => { /* return ListResourcesResult  */ })
.WithReadResourceHandler(async (ctx, ct)   => { /* return ReadResourceResult   */ })
.WithListResourceTemplatesHandler(async (ctx, ct) => { /* return ListResourceTemplatesResult */ })
```

---

### Prompts (list + get)

A prompt is a named instruction template the user invokes by name. `WithListPromptsHandler` advertises what prompts exist and what arguments they take. `WithGetPromptHandler` receives the argument values and returns the rendered message(s) for the client to send to the model.

```csharp
builder.Services
    .AddMcpServer()

    // ── 1. Advertise available prompts and their parameters ──────────────────
    .WithListPromptsHandler(async (ctx, ct) =>
    {
        return new ListPromptsResult
        {
            Prompts =
            [
                new Prompt
                {
                    Name        = "CreateBugReport",
                    Description = "Generates a structured bug report and creates it in Plane",
                    Arguments   =
                    [
                        new PromptArgument
                        {
                            Name        = "title",
                            Description = "Short title for the bug",
                            Required    = true
                        },
                        new PromptArgument
                        {
                            Name        = "steps",
                            Description = "Steps to reproduce the bug",
                            Required    = true
                        }
                    ]
                },
                new Prompt
                {
                    Name        = "SprintStandup",
                    Description = "Summarises all in-progress work items as a standup update",
                    Arguments   = []    // no parameters
                }
            ]
        };
    })

    // ── 2. Render the prompt when the user invokes it ────────────────────────
    .WithGetPromptHandler(async (ctx, ct) =>
    {
        var name = ctx.Params?.Name
            ?? throw new McpException("Prompt name is required");

        // ctx.Params.Arguments is IDictionary<string, string> (plain strings, not JsonElement)
        var args = ctx.Params?.Arguments ?? new Dictionary<string, string>();

        return name switch
        {
            "CreateBugReport" => BuildBugReportPrompt(args),
            "SprintStandup"   => await BuildStandupPromptAsync(planeApi, ct),
            _                 => throw new McpException($"Unknown prompt: {name}")
        };
    });

// ── Prompt builders ──────────────────────────────────────────────────────────

static GetPromptResult BuildBugReportPrompt(IDictionary<string, string> args)
{
    var title = args["title"];   // required — safe to index directly
    var steps = args["steps"];

    return new GetPromptResult
    {
        Description = "Creates a structured bug report in Plane",
        Messages    =
        [
            new PromptMessage
            {
                Role    = Role.User,
                Content = new TextContentBlock
                {
                    Text = $"""
                        Create a bug report in Plane with the following details:
                        Title: {title}
                        Steps to reproduce:
                        {steps}

                        Look up the Bug state ID from plane://states, then call
                        CreateWorkItem with the title, a formatted description,
                        and that state ID.
                        """
                }
            }
        ]
    };
}

static async Task<GetPromptResult> BuildStandupPromptAsync(PlaneApiService api, CancellationToken ct)
{
    // Fetch live data to embed in the prompt — the model receives current context
    var workItemsJson = await api.GetWorkItemsAsync(ct);

    return new GetPromptResult
    {
        Description = "Sprint standup summary",
        Messages    =
        [
            new PromptMessage
            {
                Role    = Role.User,
                Content = new TextContentBlock
                {
                    Text = $"""
                        Here are the current work items from Plane:
                        {workItemsJson}

                        Summarise only the items whose state is "In Progress" or
                        "In Review" as a bullet-point standup update. Group by
                        assignee if that field is present.
                        """
                }
            }
        ]
    };
}
```

**How the flow works:**

```
User picks:   "CreateBugReport" prompt in the client UI
                  │
                  ▼
Client calls: prompts/list
Server returns: prompt "CreateBugReport" with arguments ["title", "steps"]
                  │
                  ▼
Client UI shows a form — user fills in title and steps
                  │
                  ▼
Client calls: prompts/get  { name: "CreateBugReport", arguments: { "title": "...", "steps": "..." } }
                  │
                  ▼
WithGetPromptHandler receives args["title"] and args["steps"]
Returns rendered PromptMessage(s)
                  │
                  ▼
Client sends those messages to the model — model calls CreateWorkItem tool
```

> **`Arguments` type difference**: in `WithGetPromptHandler`, `ctx.Params.Arguments` is `IDictionary<string, string>` (plain strings). In `WithCallToolHandler` it is `IDictionary<string, JsonElement>` (structured JSON). Prompts only ever receive simple string values; tools can receive any JSON type.

---

### Resource templates

Resources come in two flavours:

| Type | Example URI | Handler |
|---|---|---|
| Static | `plane://states` | `WithListResourcesHandler` — fixed URI, known upfront |
| Template | `plane://work-items/{id}` | `WithListResourceTemplatesHandler` — URI pattern, client fills in the variables |

`WithListResourceTemplatesHandler` advertises URI patterns using [RFC 6570 URI Template](https://www.rfc-editor.org/rfc/rfc6570) syntax. The client constructs a real URI by substituting the `{variable}` slots, then calls `resources/read` with it. Your `WithReadResourceHandler` receives the fully-resolved URI and handles it.

```csharp
builder.Services
    .AddMcpServer()

    // ── Advertise the templates ──────────────────────────────────────────────
    .WithListResourceTemplatesHandler(async (ctx, ct) =>
    {
        return new ListResourceTemplatesResult
        {
            ResourceTemplates =
            [
                new ResourceTemplate
                {
                    UriTemplate = "plane://work-items/{id}",
                    Name        = "Work Item by ID",
                    Description = "Fetch a single Plane work item by its UUID",
                    MimeType    = "application/json"
                },
                new ResourceTemplate
                {
                    UriTemplate = "plane://projects/{projectId}/work-items/{id}",
                    Name        = "Work Item in Project",
                    Description = "Fetch a work item scoped to a specific project"
                }
            ]
        };
    })

    // ── Handle the read once the client fills in the variables ───────────────
    .WithReadResourceHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri ?? throw new McpException("URI required");
        // uri is the fully resolved string e.g. "plane://work-items/abc-123"

        if (uri.StartsWith("plane://work-items/"))
        {
            // Range slice: takes everything after the prefix
            // "plane://work-items/".Length = 19
            // uri[19..]  →  "abc-123"
            var id = uri["plane://work-items/".Length..];

            var json = await planeApi.GetWorkItemAsync(id, ct);
            return new ReadResourceResult
            {
                Contents = [new TextResourceContents { Uri = uri, Text = json, MimeType = "application/json" }]
            };
        }

        throw new McpException($"Unknown resource URI: {uri}");
    });
```

**How the flow works:**

```
Client asks:  "what's in work item abc-123?"
                  │
                  ▼
Client calls: resources/templates/list
Server returns: "plane://work-items/{id}"
                  │
                  ▼
Client fills template: plane://work-items/abc-123
Client calls: resources/read  { uri: "plane://work-items/abc-123" }
                  │
                  ▼
WithReadResourceHandler receives uri = "plane://work-items/abc-123"
Extracts id = "abc-123"  via  uri["plane://work-items/".Length..]
Calls Plane API, returns JSON
```

> **Note**: when using the attribute approach (`[McpServerResource(UriTemplate = "...")]`), templates are registered automatically — `WithListResourceTemplatesHandler` is only needed when you are using the low-level handler approach instead of attributes.

---

### Resource subscriptions

Lets clients subscribe to a resource URI and receive a server-push notification when that data changes. The client sends `resources/subscribe`, the server registers the URI, and when the underlying data changes the server sends `notifications/resources/updated` — the client re-fetches the resource automatically.

```csharp
// A simple in-memory subscription registry
var subscriptions = new ConcurrentHashSet<string>();

builder.Services
    .AddMcpServer()
    .WithSubscribeToResourcesHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri
            ?? throw new McpException("URI is required");

        subscriptions.Add(uri);
        logger.LogInformation("Client subscribed to {Uri}", uri);
        return new EmptyResult();
    })
    .WithUnsubscribeFromResourcesHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri ?? string.Empty;
        subscriptions.TryRemove(uri);
        return new EmptyResult();
    });
```

Push the notification from a background service whenever the data actually changes (e.g., after a successful `CreateWorkItem` call):

```csharp
// Inject IMcpServer into your background service or tool handler
public class WorkItemChangeNotifier(IMcpServer mcpServer)
{
    public async Task NotifyWorkItemsChangedAsync(CancellationToken ct)
    {
        // Send to all connected clients that subscribed to this URI
        await mcpServer.SendNotificationAsync(
            "notifications/resources/updated",
            new { uri = "plane://work-items" },
            ct);
    }
}
```

Wire the notifier into `PlaneTools` so every successful create/update/delete triggers a push:

```csharp
[McpServerTool, Description("Creates a new Plane work item")]
public static async Task<string> CreateWorkItem(
    PlaneApiService api,
    WorkItemChangeNotifier notifier,
    ILogger<PlaneTools> logger,
    string name, string description, string stateId,
    CancellationToken ct)
{
    var result = await api.CreateWorkItemAsync(name, description, stateId, ct);
    await notifier.NotifyWorkItemsChangedAsync(ct);  // push update to subscribers
    return result;
}
```

---

### Completion handler

Provides autocomplete suggestions for prompt or resource argument values. The MCP client calls this as the user types — before the prompt or tool is actually invoked.

```csharp
builder.Services
    .AddMcpServer()
    .WithCompleteHandler(async (ctx, ct) =>
    {
        // ctx.Params.Ref.Type is "ref/prompt" or "ref/resource"
        // ctx.Params.Ref.Name is the prompt or resource name
        // ctx.Params.Argument.Name is the parameter being completed
        // ctx.Params.Argument.Value is what the user has typed so far

        var refName  = ctx.Params?.Ref.Name ?? string.Empty;
        var argName  = ctx.Params?.Argument.Name ?? string.Empty;
        var partial  = ctx.Params?.Argument.Value ?? string.Empty;

        // Return state-name suggestions for the CreateBugReport "stateId" parameter
        if (refName == "CreateBugReport" && argName == "stateId")
        {
            var states = await planeApi.GetStatesAsync(ct);

            var matches = states
                .Where(s => s.Name.StartsWith(partial, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Id)   // return the UUID so the model can pass it directly
                .ToList();

            return new CompleteResult
            {
                Completion = new Completion { Values = matches, HasMore = false }
            };
        }

        // Fallback — no suggestions for other parameters
        return new CompleteResult
        {
            Completion = new Completion { Values = [] }
        };
    });
```

---

### Filters

Middleware that intercepts every MCP message or request. Useful for cross-cutting concerns like auth, tracing, or rate limiting. Filters are registered as DI services so constructor injection works normally.

**Message filter** — runs on every inbound message (requests + one-way notifications):

```csharp
builder.Services
    .AddMcpServer()
    .WithMessageFilters(f => f.Add<TracingMessageFilter>());

public class TracingMessageFilter(ILogger<TracingMessageFilter> logger) : IMcpMessageFilter
{
    public async Task OnMessageAsync(IMcpMessageFilterContext ctx, Func<Task> next)
    {
        var sw = Stopwatch.StartNew();
        logger.LogDebug("→ MCP {Method}", ctx.Message.Method);

        await next();   // call the next filter or the actual handler

        logger.LogDebug("← MCP {Method} in {Ms}ms", ctx.Message.Method, sw.ElapsedMilliseconds);
    }
}
```

**Request filter** — runs only on requests that expect a response (not fire-and-forget notifications). Use this for auth checks so you can reject with an error before the handler runs:

```csharp
builder.Services
    .AddMcpServer()
    .WithRequestFilters(f => f.Add<ApiKeyRequestFilter>());

public class ApiKeyRequestFilter(IConfiguration config) : IMcpRequestFilter
{
    private readonly string? _expectedKey = config["McpAccessKey"];

    public async Task OnRequestAsync(IMcpRequestFilterContext ctx, Func<Task> next)
    {
        // Only guard write operations; allow reads through
        if (ctx.Request.Method is "tools/call" or "prompts/get")
        {
            var providedKey = ctx.Request.Params
                ?.RootElement.GetProperty("_meta")
                .GetProperty("x-mcp-key")
                .GetString();

            if (providedKey != _expectedKey)
            {
                ctx.Abort(new McpException("Unauthorized: invalid MCP key"));
                return;                 // do NOT call next() after Abort
            }
        }

        await next();
    }
}
```

---

### MCP protocol-level logging

Lets the connected client dynamically raise or lower the server's log verbosity at runtime via the MCP protocol itself. This is separate from the `LogLevel` set at host startup — it lets a developer bump verbosity for a single debug session without restarting.

```csharp
// Keep a mutable minimum level that the handler can flip at runtime
var logLevelSwitch = new LoggingLevelSwitch(LogEventLevel.Information); // Serilog example

builder.Services
    .AddSingleton(logLevelSwitch)
    .AddMcpServer()
    .WithSetLoggingLevelHandler(async (ctx, ct) =>
    {
        // MCP level string → .NET LogLevel
        var mcpLevel = ctx.Params?.Level ?? "info";

        logLevelSwitch.MinimumLevel = mcpLevel switch
        {
            "debug"   => LogEventLevel.Debug,
            "info"    => LogEventLevel.Information,
            "warning" => LogEventLevel.Warning,
            "error"   => LogEventLevel.Error,
            _         => LogEventLevel.Information
        };

        logger.LogInformation("Log level changed to {Level} by MCP client", mcpLevel);
        return new EmptyResult();
    });
```

If you're using the default `Microsoft.Extensions.Logging` without Serilog, swap the switch for a custom `ILoggerProvider` that wraps a `LogLevel` field you update from the handler.

---

### Stream transport

Use when you already have a pair of raw `Stream` objects — a TCP socket, named pipe, WebSocket, in-process `Pipe`, etc. — and want to skip the stdio wiring.

```csharp
.WithStreamServerTransport(inputStream, outputStream)
```

**TCP socket example** — accept one client connection and serve it over the raw socket stream:

```csharp
var listener = new TcpListener(IPAddress.Loopback, 9000);
listener.Start();

Console.Error.WriteLine("Waiting for MCP client on tcp://127.0.0.1:9000 ...");
using var client = await listener.AcceptTcpClientAsync();
var stream = client.GetStream();   // NetworkStream is both readable and writable

var builder = Host.CreateApplicationBuilder(args);
builder.Services
    .AddSingleton<PlaneApiService>()
    .AddMcpServer()
    .WithStreamServerTransport(stream, stream)  // same stream for in and out
    .WithToolsFromAssembly(typeof(PlaneTools).Assembly);

await builder.Build().RunAsync();
```

**Named pipe example** — useful for inter-process communication on the same machine:

```csharp
await using var pipe = new NamedPipeServerStream(
    "plane-mcp",
    PipeDirection.InOut,
    maxNumberOfServerInstances: 1,
    transmissionMode: PipeTransmissionMode.Byte,
    options: PipeOptions.Asynchronous);

await pipe.WaitForConnectionAsync();

builder.Services
    .AddMcpServer()
    .WithStreamServerTransport(pipe, pipe);
```

---

## Note: Tools vs. Resources across clients

State IDs are exposed as the `plane://states` **resource**, not a tool. How an agent reaches that resource depends on the **client**, not the model's intelligence:

- **Claude Code** wraps resource-reading in a tool (`ReadMcpResourceTool`), so its agent loop can fetch `plane://states` autonomously and resolve a `stateId` on its own.
- **VS Code Copilot (agent mode)** does *not* auto-invoke MCP resources — it only auto-invokes **tools**. Resources must be attached manually as context: in the Chat input click **Add Context (📎) → MCP Resources… → `plane-mcp-server` → "All States"**, then prompt. Without this, Copilot can't resolve the `stateId` and may fall back to running the server from the terminal (avoid — it puts the API key on the command line and won't work anyway, since the server is a stdio JSON-RPC loop, not a CLI).

For client-agnostic access, expose state lookup as a **tool** (e.g. `list_states`) so any client can call it without depending on resource support.
