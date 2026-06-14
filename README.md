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
- [Available MCP Tools](#available-mcp-tools)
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
├── Program.cs            # Host bootstrap, DI wiring, MCP server init
├── PlaneApiService.cs    # HTTP client wrapper for Plane REST API
├── PlaneTools.cs         # MCP tool definitions (auto-discovered)
├── appsettings.json      # Non-secret config (BaseUrl, Workspace, ProjectId)
├── dotnet-mcp-starter.csproj
└── .vscode/
    └── mcp.json          # VS Code MCP client registration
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
dotnet user-secrets set "PlaneApiKey" "your-plane-api-key"
```

Generate your API key in Plane at **Profile → API Tokens**.

To verify the secret is stored:

```bash
dotnet user-secrets list
```

> **Environment variable alternative**: set `PlaneApiKey` as an environment variable instead of using user secrets. Environment variables take precedence.

---

## Build & Run

```bash
# Restore packages and build
dotnet build

# Run the MCP server (stdio mode — for direct client use)
dotnet run --project dotnet-mcp-starter.csproj
```

When running in stdio mode the process stays alive, waiting for MCP JSON-RPC messages on stdin. stdout is reserved exclusively for protocol messages; all application logs go to stderr.

---

## Available MCP Tools

| Tool | Description |
|---|---|
| `GetAllWorkItemStatuses` | Returns all workflow states (e.g., Backlog, Todo, In Progress, Done) for the configured project. Use this first to get valid `stateId` values. |
| `CreateWorkItem` | Creates a new work item with a `name`, `description`, and `stateId`. |

### `CreateWorkItem` parameters

| Parameter | Type | Description |
|---|---|---|
| `name` | string | Short title for the work item |
| `description` | string | Detailed description; include acceptance criteria where applicable |
| `stateId` | string | UUID of the target state — obtained from `GetAllWorkItemStatuses` |

---

## Testing with MCP Inspector

[MCP Inspector](https://github.com/modelcontextprotocol/inspector) is a browser-based tool for interactively calling MCP server tools without a full client like Claude.

### Install and launch

```bash
npx @modelcontextprotocol/inspector dotnet run --project "F:\Projects\proof-box\AI-DataScience\dotnet-mcp-starter\dotnet-mcp-starter.csproj"
```

This starts the Inspector UI (usually at `http://localhost:5173`) and spawns the MCP server as a child process connected via stdio.

### Using the Inspector

1. Open `http://localhost:5173` in your browser.
2. The **Tools** tab lists all discovered tools — you should see `GetAllWorkItemStatuses` and `CreateWorkItem`.
3. Click **`GetAllWorkItemStatuses`** → **Run Tool**. The response JSON will contain state objects with `id` and `name` fields.
4. Copy a state `id` from the response.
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
            "args": [
                "run",
                "--project",
                "F:\\Projects\\proof-box\\AI-DataScience\\dotnet-mcp-starter\\dotnet-mcp-starter.csproj"
            ]
        }
    },
    "inputs": []
}
```

**Steps:**

1. Update the `args` path to match your local clone location.
2. Open the workspace in VS Code.
3. Open the Command Palette (`Ctrl+Shift+P`) and run **"MCP: List Servers"** — `plane-mcp-server` should appear with a green status indicator.
4. In a Copilot Chat or Claude chat window, the Plane tools are now available.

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
3. Open a new conversation. Click the **tools icon** (hammer) in the message bar — you should see `GetAllWorkItemStatuses` and `CreateWorkItem` listed under `plane-mcp-server`.
4. Claude will automatically invoke these tools when your prompt calls for Plane interactions.

### Faster startup with `dotnet publish`

`dotnet run` recompiles on every launch, which adds a few seconds. For a snappier experience publish a self-contained binary and point the config at the exe:

```bash
dotnet publish -c Release -o ./publish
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

## How It Works

```
Claude / VS Code / Inspector
        │  JSON-RPC over stdio
        ▼
  Program.cs  ──── builds MCP server, discovers [McpServerTool] methods
        │
  PlaneTools.cs  ── static methods decorated with [McpServerTool]
        │               DI injects PlaneApiService automatically
        ▼
  PlaneApiService.cs  ── HTTP calls to https://api.plane.so
        │                   authenticated via X-API-Key header
        ▼
  Plane REST API
```

`WithToolsFromAssembly()` scans the assembly at startup for any class annotated with `[McpServerToolType]` and registers each `[McpServerTool]` method. Method parameters that are registered in the DI container (like `PlaneApiService`) are injected automatically; the remaining parameters are filled by the MCP client call arguments.

Logs never reach stdout — `AddConsole` is configured with `LogToStandardErrorThreshold = LogLevel.Trace` so the stdio JSON-RPC channel stays clean.
