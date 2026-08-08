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
- [Logging](#logging)
- [How It Works](#how-it-works)
- [MCP Server Builder API](#mcp-server-builder-api)
- [Tools vs. Resources Across Clients](#tools-vs-resources-across-clients)
- [MCP Sampling: Text, Annotations, and Meta](#mcp-sampling-text-annotations-and-meta)
- [Configuration Sources and Environment Variables](#configuration-sources-and-environment-variables)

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

### Restarting the server in Claude Code (after a code change)

This repo's `.mcp.json` launches the server with **`dotnet exec`**, not `dotnet run`:

```json
{
  "mcpServers": {
    "plane-mcp-server": {
      "command": "dotnet",
      "args": ["exec", "dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll"],
      "env": {
        "BaseUrl": "https://api.plane.so/",
        "Workspace": "your-workspace-slug",
        "ProjectId": "your-project-id",
        "PlaneApiKey": "${PLANE_API_KEY}"
      }
    }
  }
}
```

`dotnet exec <dll>` runs the **already-compiled** DLL as-is — it does **not** restore or recompile (that's the difference from `dotnet run`). Startup is fast, but the running server always reflects the **last Release build**, never your current source. So the loop after any change to `Plane.Core` (tools, resources, prompts, or their signatures) is:

```bash
# 1. Rebuild the Release DLL that .mcp.json points at
dotnet build dotnet-mcp-starter/dotnet-mcp-starter.csproj -c Release

# 2. Restart the server so Claude Code re-launches the fresh DLL
```

**Step 2 — how to restart inside Claude Code:** type `/mcp` in the prompt and reconnect `plane-mcp-server`.

> ⚠️ **Reconnect ≠ recompile — and often ≠ true restart.** `/mcp` reconnecting may re-attach to the *same still-running process* (the old DLL). If tools still misbehave after a reconnect, the process didn't actually restart. Force a fresh launch by one of:
> - **Reload the window / restart Claude Code** — spawns a new child process for the server.
> - **Kill the running server process**, then let Claude Code relaunch it (run in PowerShell):
>   ```powershell
>   # find the dotnet process running the server DLL, then stop it
>   Get-CimInstance Win32_Process | 
    Where-Object { $_.CommandLine -like '*.dll*' -or $_.Name -eq 'dotnet.exe' } | 
    Select-Object ProcessId, Name, CommandLine | 
    Format-Table -AutoSize

    Stop-Process -Id 24260 -Force

    $env:PLANE_API_KEY = (Get-ItemPropertyValue -Path 'HKCU:\Environment' -Name 'PLANE_API_KEY')
claude

    
**Two traps to remember:**

1. **Forgetting step 1.** If you skip the rebuild, `exec` silently relaunches the *old* binary — your change appears to have no effect. Always rebuild Release first.
2. **A locked DLL fails the build.** If the server is still running, the Release DLL is locked and `dotnet build` errors with `MSB3021 / MSB3027: file is locked by ".NET Host (<pid>)"` (`MSB3026` is only the intermediate retry warning). Stop that process first (see the kill command above), then rebuild.

A signature change (adding/removing a tool, renaming a parameter, fixing a special-parameter type like `IProgress<ProgressNotificationValue>`) **requires** this rebuild-and-restart before Claude Code sees the corrected tool schema — a plain reconnect against the stale DLL will keep advertising the old schema.

### Restarting after a *config* change (not a code change)

Editing `.mcp.json`, or changing an environment variable it references, needs a different remedy — no rebuild, but a **stronger restart**. `/mcp` reconnect is not enough:

| What changed | What's needed | Why |
|---|---|---|
| C# source | rebuild Release, then reconnect or relaunch | `dotnet exec` never recompiles |
| `.mcp.json` contents | restart Claude Code | the file is read at session startup |
| `PLANE_API_KEY` value | **fully quit and reopen** Claude Code / VS Code | a process inherits its environment at launch and can never see a later change |

The third row is the one that costs people time. `[Environment]::SetEnvironmentVariable(...,'User')` writes to `HKCU:\Environment`, but every already-running process — including your terminal and Claude Code — keeps the environment block it was handed at spawn time. Reconnecting the server doesn't help, because Claude Code is passing along its own stale copy. Only a full relaunch picks up the new value.

Verify what Claude Code currently resolves, from outside a session:

```bash
claude mcp list                        # connection status + missing-variable warnings
claude mcp get plane-mcp-server        # the resolved command, args, and env for one server
```

**Unset variables fail quietly.** If `PLANE_API_KEY` has no value and no `:-default` fallback, Claude Code does *not* refuse to start the server. It loads the config, prints a missing-variable warning in `claude mcp list`, and passes the **literal text `${PLANE_API_KEY}`** through as the value. Because the `env` block outranks user secrets, the server then starts happily with a nonsense key and every Plane call comes back `401`. A tool that fails with an auth error rather than a startup error is the signature of this — check `claude mcp list` before debugging the C#.

So the full sequence after setting the key for the first time:

```powershell
.\scripts\setup-env.ps1     # sets PLANE_API_KEY at User scope
# quit VS Code / Claude Code completely — not just reload the window
claude mcp list             # confirm no missing-variable warning
```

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

### Scaling handlers — avoiding the giant `switch`

The `WithReadResourceHandler` examples above match URIs with `if`/`switch`. That works for three resources; with thirty it becomes an unmaintainable wall where every new resource means editing the same method. The fix is the strategy pattern: one small class per resource, discovered via DI, and a dispatcher that picks the right one.

Each handler declares what it can handle and how to handle it:

```csharp
public interface IMcpResourceHandler
{
    // The prefix, exact URI, or template pattern this class handles
    string UriPattern { get; }

    // Checks if this handler is responsible for the incoming URI
    bool CanHandle(string uri);

    // Executes the actual data retrieval logic
    Task<ReadResourceResult> HandleAsync(string uri, CancellationToken ct);
}
```

One class per resource — each with its own dependencies, each independently testable:

```csharp
// ── Exact-URI handler ────────────────────────────────────────────────────────
public class StatesResourceHandler : IMcpResourceHandler
{
    private readonly PlaneApiService _planeApi;

    public StatesResourceHandler(PlaneApiService planeApi) => _planeApi = planeApi;

    public string UriPattern => "plane://states";

    public bool CanHandle(string uri) => uri == UriPattern;

    public async Task<ReadResourceResult> HandleAsync(string uri, CancellationToken ct)
    {
        var json = await _planeApi.GetStatesAsync(ct);
        return new ReadResourceResult
        {
            Contents = [new TextResourceContents
            {
                Uri = uri, Text = json, MimeType = "application/json"
            }]
        };
    }
}

// ── Prefix/template handler ──────────────────────────────────────────────────
public class WorkItemResourceHandler : IMcpResourceHandler
{
    private readonly PlaneApiService _planeApi;

    public WorkItemResourceHandler(PlaneApiService planeApi) => _planeApi = planeApi;

    public string UriPattern => "plane://work-items/{id}";

    // Matches plane://work-items/<anything-non-empty>
    public bool CanHandle(string uri) =>
        uri.StartsWith("plane://work-items/") &&
        uri.Length > "plane://work-items/".Length;

    public async Task<ReadResourceResult> HandleAsync(string uri, CancellationToken ct)
    {
        var id = uri["plane://work-items/".Length..];
        var json = await _planeApi.GetWorkItemAsync(id, ct);
        return new ReadResourceResult
        {
            Contents = [new TextResourceContents
            {
                Uri = uri, Text = json, MimeType = "application/json"
            }]
        };
    }
}
```

Register every handler under the same interface, then the dispatcher shrinks to a lookup — it never changes again, no matter how many resources you add:

```csharp
// ── DI registration — adding a resource = adding one line here ──────────────
builder.Services.AddSingleton<IMcpResourceHandler, StatesResourceHandler>();
builder.Services.AddSingleton<IMcpResourceHandler, WorkItemResourceHandler>();
// ...or auto-register every implementation in the assembly with Scrutor:
// builder.Services.Scan(s => s.FromAssemblyOf<IMcpResourceHandler>()
//     .AddClasses(c => c.AssignableTo<IMcpResourceHandler>())
//     .AsImplementedInterfaces().WithSingletonLifetime());

builder.Services
    .AddMcpServer()
    .WithReadResourceHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri ?? throw new McpException("URI required");

        // Resolve ALL registered handlers and pick the one that claims this URI
        var handlers = ctx.Services!.GetRequiredService<IEnumerable<IMcpResourceHandler>>();

        var handler = handlers.FirstOrDefault(h => h.CanHandle(uri))
            ?? throw new McpException($"Unknown resource URI: {uri}");

        return await handler.HandleAsync(uri, ct);
    });
```

**How the flow works:**

```
Client calls: resources/read  { uri: "plane://work-items/abc-123" }
                  │
                  ▼
Dispatcher asks each handler: CanHandle(uri)?
  StatesResourceHandler    →  false  (uri != "plane://states")
  WorkItemResourceHandler  →  true   (starts with "plane://work-items/")
                  │
                  ▼
WorkItemResourceHandler.HandleAsync extracts id = "abc-123"
Calls Plane API, returns ReadResourceResult
```

The `UriPattern` property doubles as the advertisement source — `WithListResourcesHandler` / `WithListResourceTemplatesHandler` can build their result lists from the same registered handlers, so the list and read sides can never drift apart:

```csharp
.WithListResourceTemplatesHandler(async (ctx, ct) =>
{
    var handlers = ctx.Services!.GetRequiredService<IEnumerable<IMcpResourceHandler>>();
    return new ListResourceTemplatesResult
    {
        ResourceTemplates = handlers
            .Select(h => new ResourceTemplate { UriTemplate = h.UriPattern })
            .ToList()
    };
})
```

> **Note**: the same pattern applies to tools and prompts — an `IMcpToolHandler` with `string Name` + `HandleAsync(args, ct)` replaces the `switch` in `WithCallToolHandler`, and an `IMcpPromptHandler` does the same for `WithGetPromptHandler`. If handler order matters (overlapping prefixes), register the most specific handlers first or add a `Priority` property.

---

### Returning more than text — content block types

Every example so far returns `TextContentBlock` / `TextResourceContents`, but MCP results are arrays of content blocks and text is only one kind. Tools and prompts can return images and audio; resources can return raw binary. Which blocks the client actually renders depends on the client (Claude, Inspector, etc.), but the protocol supports all of these.

#### Images from tools (`ImageContentBlock`)

If a tool generates a chart, captures a screenshot, or processes an image, return it directly as a base64-encoded string — no need to write it to disk and hand back a path:

```csharp
.WithCallToolHandler(async (ctx, ct) =>
{
    // e.g. render a burndown chart for the current sprint
    byte[] pngBytes = await chartService.RenderBurndownPngAsync(ct);

    return new CallToolResult
    {
        Content =
        [
            new ImageContentBlock
            {
                Data     = Convert.ToBase64String(pngBytes),  // base64, no data: prefix
                MimeType = "image/png"
            }
        ]
    };
});
```

#### Audio from tools (`AudioContentBlock`)

Same shape as images — base64 data plus a mime type. Useful for TTS output, recorded notifications, or any audio a tool produces:

```csharp
byte[] wavBytes = await ttsService.SynthesizeAsync("Sprint standup summary…", ct);

return new CallToolResult
{
    Content =
    [
        new AudioContentBlock
        {
            Data     = Convert.ToBase64String(wavBytes),
            MimeType = "audio/wav"   // or audio/mpeg, audio/ogg…
        }
    ]
};
```

#### Binary resources (`BlobResourceContents`)

For `ReadResourceResult`, when the resource is not text (a PDF export, a ZIP, an image file), use `BlobResourceContents` instead of `TextResourceContents`:

```csharp
.WithReadResourceHandler(async (ctx, ct) =>
{
    var uri = ctx.Params?.Uri ?? throw new McpException("URI required");

    // e.g. plane://exports/sprint-report.pdf
    byte[] pdfBytes = await exportService.GetSprintReportAsync(ct);

    return new ReadResourceResult
    {
        Contents =
        [
            new BlobResourceContents
            {
                Uri      = uri,
                Blob     = Convert.ToBase64String(pdfBytes),  // base64-encoded binary
                MimeType = "application/pdf"
            }
        ]
    };
});
```

#### Returning `ReadResourceResult` directly (attribute-based resources)

The low-level handler above always builds a `ReadResourceResult` by hand — but attribute-based resources (the approach this project uses in `PlaneResources.cs`) don't have to. A `[McpServerResource]` method can simply return a `string`, and the framework wraps it in a `TextResourceContents` with a text mime type automatically:

```csharp
// Framework does the wrapping — fine for JSON/text
[McpServerResource(UriTemplate = "plane://work-items/{id}")]
public static async Task<string> GetWorkItem(PlaneApiService api, string id, CancellationToken ct)
    => await api.GetWorkItemAsync(id, ct);
```

Return a `ReadResourceResult` directly instead when the default wrapping is wrong — i.e. when you need control over anything besides the text itself:

- **Binary content** — a `string` return can only ever become `TextResourceContents`; PDFs, images, and archives need `BlobResourceContents`.
- **An explicit `MimeType`** — so the client knows to render `application/json` vs `application/pdf` vs `image/png` rather than treating everything as plain text.
- **An explicit `Uri`** — e.g. echoing back the fully-resolved template URI.
- **Multiple `Contents` entries** — one read returning several files (say, a report plus its raw data).

```csharp
[McpServerResource(UriTemplate = "plane://attachments/{id}")]
public static ReadResourceResult GetAttachment(string id) => new()
{
    Contents = [new BlobResourceContents
    {
        Uri = $"plane://attachments/{id}",
        MimeType = "application/pdf",
        Blob = Convert.ToBase64String(File.ReadAllBytes($"/cache/{id}.pdf"))
    }]
};
```

Rule of thumb: return `string` for textual data where the defaults are fine (this project's resources all qualify); return `ReadResourceResult` the moment the content is binary or the metadata matters.

#### Mixing blocks in one result

`Content` is an array — one tool call can return text *and* an image together, e.g. a summary paragraph plus the chart it describes:

```csharp
return new CallToolResult
{
    Content =
    [
        new TextContentBlock  { Text = "Sprint velocity is trending down 12% — chart attached." },
        new ImageContentBlock { Data = chartBase64, MimeType = "image/png" }
    ]
};
```

#### Embedding vs linking resources (`EmbeddedResourceBlock` / `ResourceLinkBlock`)

A tool result can carry a whole resource two ways. **Embed** it when the client should get the bytes right now, in-band:

```csharp
return new CallToolResult
{
    Content =
    [
        new TextContentBlock { Text = "Export complete — report attached." },
        new EmbeddedResourceBlock
        {
            Resource = new BlobResourceContents
            {
                Uri      = "plane://exports/sprint-report.pdf",
                MimeType = "application/pdf",
                Blob     = Convert.ToBase64String(pdfBytes)
            }
        }
    ]
};
```

**Link** it when the payload is large or the client may not need it — return just the URI and let the client decide whether to follow up with `resources/read`:

```csharp
return new CallToolResult
{
    Content =
    [
        new TextContentBlock { Text = "Export complete." },
        new ResourceLinkBlock
        {
            Uri         = "plane://exports/sprint-report.pdf",
            Name        = "sprint-report.pdf",
            Description = "PDF export of the current sprint",
            MimeType    = "application/pdf"
        }
    ]
};
```

Embedding costs bandwidth once, unconditionally; linking costs a second round-trip only if the client actually wants the bytes. For anything beyond a few hundred KB, link.

#### Structured content — machine-readable results

`Content` blocks are for *display*; `CallToolResult` also has a `StructuredContent` property (a `JsonNode`) for *data*. A client (or its LLM) can parse structured content reliably instead of regexing a text blob, and the tool can advertise an **output schema** so the client knows the shape in advance:

```csharp
return new CallToolResult
{
    // Human/LLM-readable fallback — spec recommends always including it
    Content = [new TextContentBlock { Text = "3 open bugs, oldest is 12 days" }],

    // Machine-readable payload, validated against the tool's outputSchema
    StructuredContent = new JsonObject
    {
        ["openBugs"]     = 3,
        ["oldestAgeDays"] = 12
    }
};
```

With attribute-based tools you rarely build this by hand — set `UseStructuredContent = true` and return a typed object; the framework serializes it into `StructuredContent` *and* generates the `outputSchema` from the type:

```csharp
public record BugStats(int OpenBugs, int OldestAgeDays);

[McpServerTool(UseStructuredContent = true)]
public static async Task<BugStats> GetBugStats(PlaneApiService api, CancellationToken ct)
    => await ComputeStatsAsync(api, ct);
```

#### Signalling failure (`IsError`)

Tool *execution* failures should not be protocol errors — a protocol-level `McpException` tells the client "the call itself was malformed", while `IsError = true` tells it "the call worked, the tool failed", which lets the LLM see the error text and self-correct (retry, fix arguments, try another tool):

```csharp
return new CallToolResult
{
    IsError = true,
    Content = [new TextContentBlock { Text = "Plane API returned 404: work item not found." }]
};
```

This is the low-level equivalent of what `PlaneTools.cs` does by catching exceptions and returning an error string — with the added benefit that the client can distinguish failure results programmatically instead of pattern-matching the text.

#### Content blocks from attribute-based tools

Just like resources (previous section), `[McpServerTool]` methods don't have to return `CallToolResult` — the framework converts common return types automatically:

| Return type | Becomes |
|---|---|
| `string` | One `TextContentBlock` |
| `AIContent` / `IEnumerable<AIContent>` (e.g. `DataContent` with image bytes) | Corresponding content block(s) |
| Any other object | JSON-serialized into a `TextContentBlock` (and `StructuredContent`, when `UseStructuredContent = true`) |
| `CallToolResult` | Used as-is — full control (mixed blocks, `IsError`, `StructuredContent`) |

So the image example above can also be written without touching the low-level handler API:

```csharp
[McpServerTool]
public static async Task<DataContent> RenderBurndownChart(ChartService charts, CancellationToken ct)
{
    byte[] png = await charts.RenderBurndownPngAsync(ct);
    return new DataContent(png, "image/png");   // Microsoft.Extensions.AI type
}
```

#### Cheat sheet — what each result type accepts

| Result type | Content class | Purpose | Key properties |
|---|---|---|---|
| `CallToolResult` / `GetPromptResult` | `TextContentBlock` | Text or markdown | `Text` |
| | `ImageContentBlock` | Generated/processed images | `Data` (base64), `MimeType` |
| | `AudioContentBlock` | Audio clips (e.g. TTS output) | `Data` (base64), `MimeType` |
| | `EmbeddedResourceBlock` | Inline a full resource (text or blob) in the result | `Resource` (`TextResourceContents` / `BlobResourceContents`) |
| | `ResourceLinkBlock` | Point at a resource by URI without embedding its bytes | `Uri`, `Name`, `Description`, `MimeType` |
| `ReadResourceResult` | `TextResourceContents` | Textual files (JSON, CSV, code) | `Uri`, `Text`, `MimeType` |
| | `BlobResourceContents` | Binary files (PDFs, images, archives) | `Uri`, `Blob` (base64), `MimeType` |

Beyond the `Content` array, `CallToolResult` also carries `StructuredContent` (machine-readable `JsonNode`, paired with the tool's `outputSchema`) and `IsError` (execution failed, but the call was valid — lets the LLM read the error and self-correct).

> **Note**: base64 inflates payload size by ~33% and the whole result travels through the JSON-RPC channel, so keep binary payloads reasonably small. For large files, prefer `ResourceLinkBlock` — return the URI and let the client fetch it via `resources/read` only if it needs it. Always set `MimeType` on image/blob blocks; clients rely on it to decide how to render the data.

---

### Cursor pagination

When a server exposes many tools (or resources/prompts), returning them all in one `tools/list` response gets expensive. MCP list endpoints support pagination: the server returns a page plus an opaque `NextCursor` string; the client passes that string back as `ctx.Params.Cursor` to fetch the next page. A `null` cursor means "no more pages".

The cursor is **opaque to the client** — it never parses it, just echoes it back. The server decides what it encodes. Here it's a base64-encoded JSON payload holding the next start index:

```csharp
using System.Text.Json;

public interface IConfigurationService
{
    Task<(List<Tool> Tools, string? NextCursor)> GetToolsPageAsync(
        string? currentCursor, int pageSize, CancellationToken ct);
}

public class ConfigurationService : IConfigurationService
{
    // The complete master list of tools
    private readonly List<Tool> _allTools;

    public ConfigurationService(List<Tool> allTools)
    {
        _allTools = allTools;
    }

    public Task<(List<Tool> Tools, string? NextCursor)> GetToolsPageAsync(
        string? currentCursor,
        int pageSize,
        CancellationToken ct)
    {
        int startIndex = 0;

        // ── 1. Decode the incoming cursor (if any) ───────────────────────────
        if (!string.IsNullOrEmpty(currentCursor))
        {
            try
            {
                // The cursor is just a base64-encoded JSON payload with an index
                var decodedBytes = Convert.FromBase64String(currentCursor);
                var cursorData = JsonSerializer.Deserialize<CursorPayload>(decodedBytes);
                if (cursorData != null)
                {
                    startIndex = cursorData.NextIndex;
                }
            }
            catch
            {
                // Malformed cursor: either throw McpException or
                // safely fall back to the first page
                startIndex = 0;
            }
        }

        // ── 2. Slice out the current page ────────────────────────────────────
        var pageTools = _allTools
            .Skip(startIndex)
            .Take(pageSize)
            .ToList();

        // ── 3. Build the next cursor only if more tools remain ───────────────
        int nextIndex = startIndex + pageTools.Count;
        string? nextCursor = null;

        if (nextIndex < _allTools.Count)
        {
            var payload = new CursorPayload { NextIndex = nextIndex };
            var jsonString = JsonSerializer.Serialize(payload);

            // Base64-encode so the cursor is an opaque string to the client
            nextCursor = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(jsonString));
        }

        // ── 4. Return the page and the cursor for the next call ─────────────
        return Task.FromResult((pageTools, nextCursor));
    }

    // Internal DTO holding the cursor state
    private class CursorPayload
    {
        public int NextIndex { get; set; }
    }
}
```

Wire it into `WithListToolsHandler` — read `ctx.Params.Cursor`, return `NextCursor` on the result:

```csharp
builder.Services
    .AddMcpServer()
    .WithListToolsHandler(async (ctx, ct) =>
    {
        var configService = ctx.Services!.GetRequiredService<IConfigurationService>();

        var (tools, nextCursor) = await configService.GetToolsPageAsync(
            currentCursor: ctx.Params?.Cursor,   // null on the first call
            pageSize: 25,
            ct);

        return new ListToolsResult
        {
            Tools      = tools,
            NextCursor = nextCursor   // null = last page, client stops asking
        };
    });
```

**How the flow works:**

```
Client calls: tools/list  { }                          (no cursor — first page)
                  │
                  ▼
Server:  startIndex = 0, returns tools 0–24
         NextCursor = base64({"NextIndex":25})
                  │
                  ▼
Client calls: tools/list  { cursor: "eyJOZXh0SW5kZXgiOjI1fQ==" }
                  │
                  ▼
Server:  decodes cursor → startIndex = 25, returns tools 25–49
         no tools remain → NextCursor = null
                  │
                  ▼
Client sees NextCursor = null — stops paginating
```

> **Note**: the same `Cursor`/`NextCursor` pattern applies to `WithListResourcesHandler`, `WithListPromptsHandler`, and `WithListResourceTemplatesHandler` — every MCP list endpoint is paginated the same way. Never let clients construct cursors themselves; treat a cursor from a previous response as the only valid input.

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

## Tools vs. Resources Across Clients

State IDs are exposed as the `plane://states` **resource**, not a tool. How an agent reaches that resource depends on the **client**, not the model's intelligence:

- **Claude Code** wraps resource-reading in a tool (`ReadMcpResourceTool`), so its agent loop can fetch `plane://states` autonomously and resolve a `stateId` on its own.
- **VS Code Copilot (agent mode)** does *not* auto-invoke MCP resources — it only auto-invokes **tools**. Resources must be attached manually as context: in the Chat input click **Add Context (📎) → MCP Resources… → `plane-mcp-server` → "All States"**, then prompt. Without this, Copilot can't resolve the `stateId` and may fall back to running the server from the terminal (avoid — it puts the API key on the command line and won't work anyway, since the server is a stdio JSON-RPC loop, not a CLI).

For client-agnostic access, expose state lookup as a **tool** (e.g. `list_states`) so any client can call it without depending on resource support.

---

## MCP Sampling: `Text`, `Annotations`, and `Meta`

Sampling is the server asking the **client's** LLM to generate something (`AutoDescribeWorkItem` uses it via `McpServer.SampleAsync`). Each message you send or receive is built from **content blocks** (`TextContentBlock`, `ImageContentBlock`, …). Every content block carries three fields worth understanding:

| Field | Who reads it | Shown on screen? | Purpose |
|---|---|---|---|
| `Text` | the LLM | ✅ yes (it *is* the prompt) | The actual instruction/content sent to the model. |
| `Annotations` | the **client app's logic** | maybe (client decides) | Hints about *how* to treat the content — audience, priority, freshness. |
| `Meta` (`_meta`) | **any code that inspects the message** (client, proxy, inspector) | ❌ never — raw data | Free-form app-specific metadata that rides along the wire. Not defined by the MCP spec. |

Direction matters: a server-issued `SampleAsync` request flows **server → client**, so anything the server puts in `Annotations`/`Meta` is only useful to something on the **client** side (or a proxy/inspector in between). Off-the-shelf clients (Claude Desktop, Claude Code) ignore `_meta` — it only becomes useful when you control the client (like `dotnet-mcp-starter-client`) and read it in your own `SamplingHandler`.

### `Text` — the prompt itself

```csharp
new TextContentBlock
{
    Text = $"Write a concise 2-sentence description for a software work item titled: \"{name}\". " +
           "Focus on what needs to be done and why. No bullet points."
}
```

This is the only required field. For a single-message sampling call (like `AutoDescribeWorkItem`), it's usually the *only* field you need — leave `Annotations` and `Meta` `null`.

### `Annotations` — hints to the client

An optional object with three optional fields:

| Field | Meaning | Example value |
|---|---|---|
| `Audience` | Who the content is for — `Role.User`, `Role.Assistant`, or both | `[Role.Assistant]` = model-only, don't show the user |
| `Priority` | Importance `0.0`–`1.0` — used when the client must trim context | `1.0` = must-keep, `0.2` = drop first |
| `LastModified` | When the content was last changed | timestamp of a source document |

They are **hints, not rules** — the client decides whether to honor them.

**Example use cases (in this project):**

- **`Audience`** — you add a *second* message giving the model background (project coding style, existing item titles) that must never be shown to the user. Tag that block `Audience = [Role.Assistant]`; keep the main instruction `[Role.User]`.
- **`Priority`** — you send the main instruction plus two optional context blocks. On a client with a small context window, mark the extras `Priority = 0.2` so they're dropped before the instruction (`Priority = 1.0`).
- **`LastModified`** — you feed the *existing* work-item description in for a rewrite; stamp it with `LastModified` so the client knows whether it's current or stale.

```csharp
new TextContentBlock
{
    Text = existingDescription,
    Annotations = new()
    {
        Audience = [Role.Assistant],
        Priority = 0.3f,
        LastModified = DateTimeOffset.UtcNow,
    }
}
```

### `Meta` (`_meta`) — machine-readable tag, never displayed

`Meta` produces **no logs or UI by itself** — it's an invisible sticker on the message. It's only useful if the *receiving* side reads it. Since sampling flows server → client, the server's `Meta` is read by the **client** (or a proxy/MCP Inspector in the middle), never by the server. For server-side tracing, use `ILogger` instead — `Meta` is not a logging mechanism.

**Example use cases:**

- **Round-trip tracing in a custom client** — the server attaches `Meta = { ["workItemName"] = name, ["requestId"] = Guid.NewGuid().ToString() }`. Your `dotnet-mcp-starter-client` `SamplingHandler` reads `request.Messages[0].Content[0].Meta` and logs which item triggered which sampling call.
- **Prompt A/B testing** — `Meta = { ["promptVersion"] = "v2" }` lets the client branch on or record which prompt style produced a response.
- **Debugging via MCP Inspector** — the Inspector shows raw JSON, so `_meta` is visible there for eyeballing message flow even without custom client code.

```csharp
// SERVER side — attach metadata to the outgoing sampling message
new TextContentBlock
{
    Text = promptText,
    Meta = new Dictionary<string, object?>
    {
        ["workItemName"] = name,
        ["requestId"]    = Guid.NewGuid().ToString(),
    }
}

// CLIENT side (dotnet-mcp-starter-client SamplingHandler) — the only place it's read
SamplingHandler = async (request, progress, ct) =>
{
    var meta = (request!.Messages[0].Content[0] as TextContentBlock)?.Meta;
    logger.LogInformation("sampling meta: {Meta}", meta);   // now YOU can trace/route on it
    // ... call the LLM and return a CreateMessageResult ...
};
```

### Rule of thumb

| Situation | Set `Annotations`? | Set `Meta`? |
|---|---|---|
| Single-message sampling, off-the-shelf client (Claude Desktop/Code) | ❌ | ❌ |
| Multiple messages, want context trimming / audience control | ✅ | ❌ |
| You own both server **and** client, want tracing/routing/A-B data | maybe | ✅ |
| You only need server-side logging | ❌ (use `ILogger`) | ❌ (use `ILogger`) |

For `AutoDescribeWorkItem` today: one user message, off-the-shelf client → **skip both**. Reach for them only when you (a) add context messages, or (b) run a custom client that reads the extra data.

---

## Configuration Sources and Environment Variables

The server reads four values — `PlaneApiKey`, `BaseUrl`, `Workspace`, `ProjectId` — from three layered sources. This section covers which layer wins, what survives NuGet packaging, and where environment variables actually live on Windows.

### The client never sees the API key

A common misconception. Only the **server process** reads `PlaneApiKey`; it uses it to set the `X-API-Key` header when calling Plane's REST API. The MCP client (Claude Code, Claude Desktop, Inspector) speaks JSON-RPC to the server and has no idea Plane exists.

| Transport | Who holds the Plane key | How the client authenticates |
|---|---|---|
| stdio | the server, which the client launches as a child process | n/a — same machine, same user |
| HTTP | the server, wherever it's deployed | `X-MCP-Key` header against *your* server |

For HTTP that separation is the point: one shared Plane key server-side, per-client access keys in front of it.

### Precedence — last provider wins

`dotnet-mcp-starter/Program.cs` builds the chain explicitly:

```csharp
builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables();       // ← registered last, so it wins
```

```
appsettings.json  →  user secrets  →  environment variables
   (checked in)       (your box)         (highest priority)
```

Both file layers are `optional: true` **by design**. That is what makes the server shareable: a teammate who has neither `appsettings.json` nor a user-secrets store can supply all four values from their MCP client's `env` block alone. With `optional: false` the host throws `FileNotFoundException` at startup before the per-value validation ever runs.

Overriding is **per key**, not all-or-nothing: setting a `Workspace` env var overrides only `Workspace` and leaves `BaseUrl` coming from the JSON.

Env var names must match the config keys exactly — `PlaneApiKey`, not `PLANE_API_KEY` — because `AddEnvironmentVariables()` is registered with no prefix.

| Value | Belongs in | Why |
|---|---|---|
| `BaseUrl`, `Workspace`, `ProjectId` | `appsettings.json`, or the `env` block of a shared `.mcp.json` | not secret, safe to commit |
| `PlaneApiKey` | user secrets (solo local dev) | secret, must never be committed |
| `PlaneApiKey` | environment variable (shared config, prod, container, shipped package) | secret stores are per-machine and don't travel |

### `appsettings.json` is found next to the DLL, not in your working directory

`SetBasePath(AppContext.BaseDirectory)` anchors config to the **install/output directory**. A consumer who drops their own `appsettings.json` into the folder they run from will find it silently ignored — the server still reads the one shipped beside the assembly.

This is why environment variables are the only layer an end user practically controls, and why a shared setup puts everything in the client's `env` block. `AddEnvironmentVariables()` reads the whole process environment, so a variable set in the user's shell — or injected by the MCP client — overrides `appsettings.json` whether or not any config file mentions it.

### What survives `dotnet pack`

Packing the stdio host as a .NET tool (`PackAsTool`), both lower layers travel with the package — which is usually **not** what you want:

- **`appsettings.json` ships inside the package** at `tools/net10.0/any/appsettings.json`, because `CopyToOutputDirectory=PreserveNewest` puts it in the publish output. Your `Workspace` and `ProjectId` go out to every consumer.
- **User secrets appear to work — but only for you.** The `UserSecretsId` GUID is compiled into the assembly as `UserSecretsIdAttribute`, so `AddUserSecrets<Program>()` still resolves `%APPDATA%\Microsoft\UserSecrets\<guid>\secrets.json` at runtime. Claude Desktop runs the tool as *you*, so it finds your key. Anyone else has no such file, and startup throws `InvalidOperationException`.

User secrets are a dev-machine mechanism; they were never meant to travel in a package. Before publishing:

1. Trim `appsettings.json` to genuinely universal defaults — keep `BaseUrl`, drop `Workspace`/`ProjectId`.
2. Document `PlaneApiKey`, `Workspace`, and `ProjectId` as required environment variables. The existing null-coalescing throws already give a clear per-value error message.

### Supplying values from `.mcp.json` (Claude Code)

To hand this server to a teammate, every value has to come from the MCP client config itself — no `appsettings.json`, no user-secrets store on their machine. `.mcp.json` is **tracked in git**, so the three non-secret values go in literally and the key goes in as a reference:

```json
{
  "mcpServers": {
    "plane-mcp-server": {
      "command": "dotnet",
      "args": ["exec", "dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll"],
      "env": {
        "BaseUrl": "https://api.plane.so/",
        "Workspace": "your-workspace-slug",
        "ProjectId": "your-project-id",
        "PlaneApiKey": "${PLANE_API_KEY}"
      }
    }
  }
}
```

`${PLANE_API_KEY}` is a *lookup instruction*, not a value. Claude Code expands `${VAR}` (and `${VAR:-default}`) from the OS environment when it spawns the server — this is Claude Code's own syntax, not shell and not .NET. The server just sees an env var named `PlaneApiKey`.

Note the two different names in play. The **config key** is `PlaneApiKey`, matching what `Program.cs` reads. The **OS variable** it's sourced from is `PLANE_API_KEY`, a conventional shell-style name that exists only for the expansion. Renaming one does not rename the other.

> Your editor may warn `Variable PLANE_API_KEY not found, did you mean ${fileExtname}?` — that's VS Code applying its own task-variable schema to a file it doesn't own. Claude Code performs this expansion itself, so the syntax complaint is spurious; the *missing variable* part, though, is worth checking.

Once an `env` block sets `PlaneApiKey`, it **outranks user secrets** — env vars are the last provider — so the fallback to your local secret store is gone.

Be aware of how an unset variable behaves: Claude Code does **not** refuse to launch. It loads the config, warns about the missing variable in `claude mcp list`, and passes the literal string `${PLANE_API_KEY}` as the value. The server starts, sends that garbage as its `X-API-Key`, and every Plane call returns `401`. See [Restarting after a config change](#restarting-after-a-config-change-not-a-code-change). Omit the `PlaneApiKey` line entirely if you'd rather keep the user-secrets fallback for solo use.

### Supplying values from `.vscode/mcp.json` (VS Code)

VS Code uses a different file, a different schema, and a different variable syntax. It has no `${VAR}` OS-environment expansion; instead it can **prompt once and cache the answer per workspace** via `inputs`:

```json
{
  "servers": {
    "plane-mcp-server": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "exec",
        "${workspaceFolder}/dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll"
      ],
      "env": {
        "BaseUrl": "https://api.plane.so/",
        "Workspace": "your-workspace-slug",
        "ProjectId": "your-project-id",
        "PlaneApiKey": "${input:planeApiKey}"
      }
    }
  },
  "inputs": [
    {
      "id": "planeApiKey",
      "type": "promptString",
      "description": "Plane API Key",
      "password": true
    }
  ]
}
```

| | Claude Code `.mcp.json` | VS Code `.vscode/mcp.json` |
|---|---|---|
| Server list key | `mcpServers` | `servers` |
| Secret source | `${PLANE_API_KEY}` from OS env | `${input:…}` prompt, cached per workspace |
| Path variables | none — relative to cwd | `${workspaceFolder}` |
| Needs the bootstrap script | yes | no |

`${workspaceFolder}` matters: a bare relative path only resolves when VS Code happens to launch from the repo root. If you'd rather both clients read the same source, swap the VS Code entry to `${env:PLANE_API_KEY}` and drop the `inputs` array.

### Bootstrapping the variable — `.env.local` and `scripts/setup-env.ps1`

Since Claude Code only *reads* `PLANE_API_KEY`, something has to set it first. `scripts/setup-env.ps1` does that from a gitignored `.env.local` at the repo root:

```
PLANE_API_KEY=<your-key>
```

```powershell
.\scripts\setup-env.ps1
```

The script is idempotent — if the variable already exists at User scope it prints a message and exits, so it's safe to re-run. Otherwise it reads `.env.local`, persists the value at User scope, and sets it in the current shell. **Restart VS Code afterwards** so Claude Code inherits it.

Execution policy: `RemoteSigned` (the Windows default) runs unsigned *local* scripts fine, so no flags are needed after a `git clone`. A repo obtained as a downloaded ZIP carries mark-of-the-web and will be blocked — use `powershell -ExecutionPolicy Bypass -File .\scripts\setup-env.ps1`.

`.gitignore` covers `.env.local`; verify with `git check-ignore -v .env.local` before your first commit. Note that `.env.local` is read **only by this script** — the server never looks for it, and there is no `DotNetEnv`-style loader in `Program.cs`.

### Teammate setup, end to end

1. `git clone` and `dotnet build -c Release`
2. Create `.env.local` with `PLANE_API_KEY=<their-key>`
3. Run `.\scripts\setup-env.ps1`
4. Restart VS Code
5. Edit `Workspace` / `ProjectId` in `.mcp.json` to their own Plane project

Step 5 is the one people miss — those values are committed, so a clone points at *your* workspace until changed. Nothing else is required: no `dotnet user-secrets set`, no `appsettings.json`.

### Setting and inspecting Windows environment variables

Store the key once, per user account, outside the repo:

```powershell
[Environment]::SetEnvironmentVariable('PLANE_API_KEY','<your-key>','User')
```

`'User'` persists it to `HKCU:\Environment` — it survives reboots, applies to every new terminal, and lives nowhere near your project folder. GUI equivalent: Win+R → `rundll32 sysdm.cpl,EditEnvironmentVariables`.

To read them back:

```powershell
[Environment]::GetEnvironmentVariable('PLANE_API_KEY','User')   # persisted value
[Environment]::GetEnvironmentVariables('User')                  # all persisted user vars
$env:PLANE_API_KEY                                              # what THIS process inherited
```

The last one is the gotcha: `$env:` is a snapshot taken when the process started. After setting a variable, an already-open terminal still shows nothing, and **Claude Code must be restarted** — it inherits its environment at launch and passes it to the server it spawns.

### HTTP host differs

`dotnet-mcp-starter-http/Program.cs` doesn't call `SetBasePath` or rebuild the source list, so it uses the default `WebApplicationBuilder` chain: `appsettings.json` → `appsettings.{Environment}.json` → user secrets (**Development only**) → environment variables → command line.

Precedence ordering is the same (env still wins), but file resolution is relative to content root rather than `AppContext.BaseDirectory`, and **user secrets don't load outside Development**. In a container, environment variables are the only viable source.
