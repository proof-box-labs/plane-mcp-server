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
- [Register in Claude Desktop](#register-in-claude-desktop)
- [How It Works](#how-it-works)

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
| `UpdateWorkItem` | Updates a work item's `name` and/or `state` by ID |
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
| `CreateBugReport` | `title`, `steps` | Looks up the Bug/Backlog state automatically, then creates the work item |
| `SprintStandup` | *(none)* | Reads all work items and returns a bullet-point summary of in-progress items |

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
4. The **Tools** tab lists `CreateWorkItem`, `UpdateWorkItem`, and `DeleteWorkItem`.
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
| `PlaneResources` | `ILogger` (method param) | `Debug`: resource requested, item count returned. |
| `PlanePrompts` | `ILogger` (method param) | `Information`: prompt invoked, result. `Warning`: expected state not found. |

> `PlaneResources` and `PlanePrompts` use the non-generic `ILogger` because C# does not allow `static` classes as `ILogger<T>` type arguments.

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
