# dotnet-mcp-starter

A minimal .NET 10 [Model Context Protocol (MCP)](https://modelcontextprotocol.io) server that connects Claude (and any other MCP-compatible client) to the [Plane](https://plane.so) project management API.

Once registered, you can tell Claude things like:

> "Create a work item called 'Fix login bug' with a detailed description and put it in the Backlog."

---

## 📌 Table of Contents

- [1. Quickstart](#1-quickstart)
  - [1.1 Prerequisites](#11-prerequisites)
  - [1.2 Project Structure](#12-project-structure)
  - [1.3 Configuration](#13-configuration)
  - [1.4 Build \& Run](#14-build--run)
  - [1.5 Testing with MCP Inspector](#15-testing-with-mcp-inspector)
- [2. Registering with Desktop Clients](#2-registering-with-desktop-clients)
  - [2.1 Registering in VS Code](#21-registering-in-vs-code)
  - [2.2 Registering in Claude Code](#22-registering-in-claude-code)
  - [2.3 Registering in Claude Desktop](#23-registering-in-claude-desktop)
- [3. Core Concepts \& MCP Capabilities](#3-core-concepts--mcp-capabilities)
  - [3.1 Tools](#31-tools)
  - [3.2 Resources](#32-resources)
  - [3.3 Prompts](#33-prompts)
- [4. Architecture \& Internal Flow](#4-architecture--internal-flow)
  - [4.1 How It Works (Request Flow)](#41-how-it-works-request-flow)
  - [4.2 Logging \& Diagnostics](#42-logging--diagnostics)
- [5. Sharing \& Deployment](#5-sharing--deployment)
  - [5.1 Publishing as a .NET Global Tool (Azure Artifacts)](#51-publishing-as-a-net-global-tool-azure-artifacts)
  - [5.2 Running Locally via Docker (HTTP Host)](#52-running-locally-via-docker-http-host)
  - [5.3 Azure Container App Deployment (Production HTTP/SSE)](#53-azure-container-app-deployment-production-httpsse)
- [6. Advanced Protocol Features (Deep Dive Reference)](#6-advanced-protocol-features-deep-dive-reference)
  - [6.1 Targeted Registration](#61-targeted-registration)
  - [6.2 Low-level Protocol Handlers](#62-low-level-protocol-handlers)
  - [6.3 Prompts (List + Get)](#63-prompts-list--get)
  - [6.4 Resource Templates](#64-resource-templates)
  - [6.5 Scaling Handlers (Strategy Pattern)](#65-scaling-handlers-strategy-pattern)
  - [6.6 Rich Content Types (Images, Audio, Binary)](#66-rich-content-types-images-audio-binary)
  - [6.7 Cursor-based Pagination](#67-cursor-based-pagination)
  - [6.8 Resource Subscriptions](#68-resource-subscriptions)
  - [6.9 Completion Handlers (Autocomplete)](#69-completion-handlers-autocomplete)
  - [6.10 Middleware Filters (Auth, Tracing)](#610-middleware-filters-auth-tracing)
  - [6.11 Protocol-Level Logging Control](#611-protocol-level-logging-control)
  - [6.12 Custom Stream Transports (TCP, Named Pipes)](#612-custom-stream-transports-tcp-named-pipes)
- [7. Client Behavior \& Advanced Configuration Reference](#7-client-behavior--advanced-configuration-reference)
  - [7.1 Tools vs. Resources Across Clients](#71-tools-vs-resources-across-clients)
  - [7.2 MCP Sampling (Client LLM Loopback)](#72-mcp-sampling-client-llm-loopback)
  - [7.3 Key Access \& Authentication Security](#73-key-access--authentication-security)
  - [7.4 Configuration Precedence](#74-configuration-precedence)
  - [7.5 App Context vs. Working Directory](#75-app-context-vs-working-directory)
  - [7.6 NuGet Tool Packaging Behavior](#76-nuget-tool-packaging-behavior)
  - [7.7 Environment Variables in Client Configs](#77-environment-variables-in-client-configs)
  - [7.8 Setting \& Inspecting Environment Variables in Windows](#78-setting--inspecting-environment-variables-in-windows)
  - [7.9 Stdio vs. HTTP Configuration Differences](#79-stdio-vs-http-configuration-differences)
  - [7.10 Stateless vs. Stateful HTTP MCP](#710-stateless-vs-stateful-http-mcp)

---

## 1. Quickstart

### 1.1 Prerequisites

| Requirement | Version | Link / Context |
| :--- | :--- | :--- |
| **[.NET SDK](https://dotnet.microsoft.com/download)** | 10.0 or later | Core application runtime |
| **[Node.js](https://nodejs.org)** | 18 or later | Required only for the MCP Inspector testing UI |
| **A [Plane](https://plane.so)** account | Cloud or self-hosted | Project management target workspace |

---

### 1.2 Project Structure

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

### 1.3 Configuration

#### `appsettings.json`

Edit this file in the host project with your Plane workspace details:

```json
{
    "BaseUrl": "https://api.plane.so/",
    "Workspace": "your-workspace-slug",
    "ProjectId": "your-project-uuid"
}
```

* **Workspace**: The slug from your Plane URL — e.g., `https://app.plane.so/your-workspace-slug/`
* **ProjectId**: Find it in Plane under **Settings → General** for your project.

#### API Key Setup (User Secrets)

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

> [!TIP]
> **Environment variable alternative**: You can set `PlaneApiKey` as an environment variable instead of using user secrets. Environment variables take precedence over secrets.

---

### 1.4 Build & Run

```bash
# Restore packages and build
dotnet build

# Run the MCP server (stdio mode — for direct client use)
dotnet run --project dotnet-mcp-starter/dotnet-mcp-starter.csproj

# Run the HTTP MCP server (listens on http://localhost:5124)
dotnet run --project dotnet-mcp-starter-http/dotnet-mcp-starter-http.csproj
```

When running in **stdio mode**, the process stays alive, waiting for MCP JSON-RPC messages on standard input (`stdin`). Standard output (`stdout`) is reserved exclusively for protocol messages; all application logs go to standard error (`stderr`).

The **HTTP server** exposes the same tools, resources, and prompts at `/mcp`. It optionally enforces an `X-MCP-Key` header if `McpAccessKey` is set in config.

---

### 1.5 Testing with MCP Inspector

[MCP Inspector](https://github.com/modelcontextprotocol/inspector) is a browser-based tool for interactively calling MCP server tools without a full client like Claude.

#### Install and launch

```bash
npx @modelcontextprotocol/inspector dotnet run --project "dotnet-mcp-starter/dotnet-mcp-starter.csproj"
```

This starts the Inspector UI (usually at `http://localhost:5173`) and spawns the MCP server as a child process connected via stdio.

#### Using the Inspector

1. Open `http://localhost:5173` in your browser.
2. The **Resources** tab lists `plane://states`, `plane://work-items`, and `plane://work-items/{id}`.
3. Fetch `plane://states` to get valid state IDs, then copy one.
4. The **Tools** tab lists `CreateWorkItem`, `BulkCreateWorkItems`, `AutoDescribeWorkItem`, `UpdateWorkItem`, and `DeleteWorkItem`.
5. Click **`CreateWorkItem`**, fill in `name`, `description`, paste the copied `stateId`, and click **Run Tool**.
6. Verify the new item appears on your Plane project board.

#### Troubleshooting Inspector

| Problem | Likely cause | Fix |
| :--- | :--- | :--- |
| "spawn error" on launch | Project path has spaces | Wrap the path in quotes in the launch command |
| Tools list is empty | Build error or missing config | Run `dotnet build` first; check `dotnet user-secrets list` |
| 401 from Plane API | Invalid or missing API key | Re-run `dotnet user-secrets set "PlaneApiKey" "..."` |
| Inspector port conflict | Port 5173 is in use | Pass `--port 5174` after `npx @modelcontextprotocol/inspector` |

---

## 2. Registering with Desktop Clients

### 2.1 Registering in VS Code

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

> [!TIP]
> If tools do not appear after making a C# code change, run **"MCP: Restart Server"** from the Command Palette to pick up the new build.

---

### 2.2 Registering in Claude Code

Claude Code (the CLI / desktop app) supports MCP servers at **three scopes**. A scope answers two questions: *where is the config stored?* and *who gets the server?*

| Scope | Stored in | Available to |
| :--- | :--- | :--- |
| **local** *(default)* | `~/.claude.json`, under a key for this project's path | Only you, and only when working in this repo |
| **project** | `.mcp.json` at the repo root (checked into git) | Everyone who clones the repo |
| **user** | `~/.claude.json`, top-level `mcpServers` | Only you, but in **every** project on your machine |

#### How this repo is registered

This repo uses **project scope** — defined via the `.mcp.json` at the root:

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

Claude Code spawns this command as a child process and speaks MCP JSON-RPC over its stdin/stdout. Because project-scoped servers arrive with the repo rather than from your own config, Claude Code asks you to **approve** them once per project before starting them. Relative paths in `.mcp.json` resolve against the repo root, so the config works for every clone — but it requires a Release build to exist (`dotnet build -c Release`).

#### The three scopes in detail

* **local**: The default when you run `claude mcp add` with no `--scope` flag. The entry is written to `~/.claude.json` under `"projects" → "<this repo's absolute path>" → "mcpServers"`. It is private to your machine (never committed) and tied to this one directory.
* **project**: Written to `.mcp.json` in the repo root, intended to be committed to git. No secrets are stored in this file — the Plane API key is loaded from the environment or user secrets instead.
* **user**: Written to the top-level `"mcpServers"` in `~/.claude.json`. Follows you into every project on your machine.

**Precedence**: If the same server name exists in multiple scopes, **local wins over project, which wins over user**.

#### Where `~/.claude.json` actually is

`~` represents your home directory, so the real file on disk is located at:

| OS | Path |
| :--- | :--- |
| Windows | `C:\Users\<you>\.claude.json` |
| macOS / Linux | `/home/<you>/.claude.json` or `/Users/<you>/.claude.json` |

It is a **single file for everything** — user scope, local scope, and project approvals all live here:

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
    }
  }
}
```

#### Managing servers with the `claude mcp` CLI

You do not need to edit any JSON by hand — all three scopes are managed by the same command, differing only in `--scope`:

```bash
# local (default — no --scope needed)
claude mcp add plane-mcp-server -- dotnet exec dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll

# project (writes .mcp.json — equivalent to the file already in this repo)
claude mcp add --scope project plane-mcp-server -- dotnet exec dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll

# user (available in all your projects)
claude mcp add --scope user plane-mcp-server -- dotnet exec F:/path/to/repo/dotnet-mcp-starter/bin/Release/net10.0/dotnet-mcp-starter.dll
```

> [!NOTE]
> Everything after `--` is the server's launch command. For **user** scope, always use an **absolute** path because the server may be started from any working directory on your machine.

Other useful commands:

```bash
claude mcp list                        # lists all registered servers + connection status
claude mcp get plane-mcp-server        # shows details for one server
claude mcp remove plane-mcp-server     # removes (add --scope to target a specific scope)
claude /mcp                            # inside a session: status, approve/reset project servers
```

The HTTP host can be registered too, using a transport type instead of a command:

```bash
claude mcp add --transport http plane-mcp-http http://localhost:5124/mcp
```

#### What Claude Code does with the server

Once connected, each MCP capability surfaces differently inside Claude Code:
* **Tools** appear as `mcp__plane-mcp-server__create_work_item`, `..._update_work_item`, etc. (C# method names are converted to snake_case) and are called autonomously.
* **Resources** (`plane://states`, etc.) are readable via Claude Code's built-in resource tools and as `@plane-mcp-server:plane://states` mentions.
* **Prompts** become slash commands: `/mcp__plane-mcp-server__create_bug`.
* **Sampling** (`AutoDescribeWorkItem`'s `SampleAsync`) is supported — Claude Code answers the server's `sampling/createMessage` request with its own model.

#### Restarting the server in Claude Code (after a C# code change)

This repo's `.mcp.json` launches the server with **`dotnet exec`**, not `dotnet run`. `dotnet exec <dll>` runs the **already-compiled** DLL as-is (it does not recompile). To apply changes to tools or resources:

1. Rebuild the Release DLL:
   ```bash
   dotnet build dotnet-mcp-starter/dotnet-mcp-starter.csproj -c Release
   ```
2. Restart the server in Claude Code: type `/mcp` in the prompt and reconnect `plane-mcp-server`.

> [!WARNING]
> **Reconnect !== true restart.** If `/mcp` reconnecting re-attaches to the same still-running process, force a fresh launch by killing the running server process:
> 
> **Windows (PowerShell):**
> ```powershell
> # 1. Find the specific MCP server processes securely (DLL, global tool, or EXE)
> Get-CimInstance Win32_Process | 
>     Where-Object { $_.CommandLine -like '*dotnet-mcp-starter*' -or $_.CommandLine -like '*plane-mcp*' } | 
>     Select-Object ProcessId, Name, CommandLine
> 
> # 2. Stop the specific process using its ProcessId
> Stop-Process -Id <PID> -Force
> 
> # Alternatively, stop all matching server processes automatically in one command:
> Get-CimInstance Win32_Process | 
>     Where-Object { $_.CommandLine -like '*dotnet-mcp-starter*' -or $_.CommandLine -like '*plane-mcp*' } | 
>     ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
> ```
> 
> **macOS / Linux (Bash):**
> ```bash
> # 1. Find the running process PID:
> ps aux | grep -E 'dotnet-mcp-starter|plane-mcp'
> 
> # 2. Kill all matching processes directly:
> pkill -f 'dotnet-mcp-starter|plane-mcp'
> ```

#### Restarting after a *config* change (not a code change)

| What changed | What's needed | Why |
| :--- | :--- | :--- |
| C# source | Rebuild Release, then reconnect or relaunch | `dotnet exec` never recompiles |
| `.mcp.json` contents | Restart Claude Code | The file is read at session startup |
| `PLANE_API_KEY` value | **Fully quit and reopen** Claude Code / VS Code | A process inherits its environment variables only at launch |

---

### 2.3 Registering in Claude Desktop

[Claude Desktop](https://claude.ai/download) reads MCP server definitions from a JSON config file.

#### Locate the config file

| OS | Path |
| :--- | :--- |
| Windows | `%APPDATA%\Claude\claude_desktop_config.json` |
| macOS | `~/Library/Application Support/Claude/claude_desktop_config.json` |

#### Add the server entry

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

#### Faster startup with `dotnet publish`

`dotnet run` recompiles on every launch. For a faster startup, publish a self-contained binary and point the config at the executable:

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

## 3. Core Concepts & MCP Capabilities

MCP capabilities surface in the C# server codebase as attributes on classes and methods.

### 3.1 Tools

Write operations — Claude/LLM calls these autonomously when the user asks it to act.

| Tool | Description |
| :--- | :--- |
| `CreateWorkItem` | Creates a new work item with a `name`, `description`, and `stateId` |
| `BulkCreateWorkItems` | Creates several work items from a comma-separated list, reporting progress after each |
| `AutoDescribeWorkItem` | Creates a work item whose description is AI-generated via sampling (the server asks the client's LLM to write it) |
| `UpdateWorkItem` | Updates a work item's `name`, `description`, and/or `state` by ID |
| `DeleteWorkItem` | Deletes a work item by ID |

#### `CreateWorkItem` parameters

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `name` | string | Short title for the work item |
| `description` | string | Detailed description; include acceptance criteria where applicable |
| `stateId` | string | UUID of the target state — read from `plane://states` resource |

#### `UpdateWorkItem` parameters

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `id` | string | Work item ID to update |
| `stateId` | string *(optional)* | New state UUID |
| `name` | string *(optional)* | New title |
| `description` | string *(optional)* | New description |

---

### 3.2 Resources

Read-only data exposed by URI — clients fetch these to give Claude context.

| URI | Description |
| :--- | :--- |
| `plane://states` | All workflow states for the project (Backlog, Todo, In Progress, Done, etc.) |
| `plane://work-items` | All work items in the project |
| `plane://work-items/{id}` | A single work item by ID |

---

### 3.3 Prompts

Reusable instruction templates users can invoke by name from the MCP client.

| Prompt | Parameters | Description |
| :--- | :--- | :--- |
| `CreateBug` | `title`, `steps` | Looks up the "Bug" state automatically, then returns an instruction to create the work item |
| `SprintStandup` | *(none)* | Reads all work items and returns a bullet-point summary of in-progress/in-review items |

---

## 4. Architecture & Internal Flow

### 4.1 How It Works (Request Flow)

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

---

### 4.2 Logging & Diagnostics

All components use `Microsoft.Extensions.Logging` (the same API as any .NET app). Logs are always written to **stderr** — never stdout — so the stdio JSON-RPC channel stays clean.

| Component | Logger type | What's logged |
| :--- | :--- | :--- |
| `PlaneApiService` | `ILogger<PlaneApiService>` (constructor) | `Debug`: request URLs, response sizes. `Information`: write operations, pagination totals. |
| `PlaneTools` | `ILogger<PlaneTools>` (method param) | `Information`: tool called / succeeded. `Error`: caught exceptions. |
| `PlaneResources` | `ILogger<PlaneResources>` (method param) | `Debug`: resource requested, item count returned. |
| `PlanePrompts` | `ILogger<PlanePrompts>` (method param) | `Information`: prompt invoked, result. `Warning`: expected state not found. |

> [!NOTE]
> `PlaneResources` and `PlanePrompts` are declared as **non-static** classes (though their methods are `static`) so they can take `ILogger<T>` as a method parameter. The bare non-generic `ILogger` is not registered in the DI container, and a static class cannot be used as a type argument.

---

## 5. Sharing & Deployment

This section walks through how to distribute and deploy your .NET MCP server, either by publishing it as a global tool to Azure Artifacts or by deploying the HTTP host to Azure Container Apps.

### 5.1 Publishing as a .NET Global Tool (Azure Artifacts)

The stdio host project (`dotnet-mcp-starter`) is configured as a packable .NET Global Tool inside [dotnet-mcp-starter.csproj](file:///F:/Projects/proof-box/AI-DataScience/dotnet-mcp-starter/dotnet-mcp-starter/dotnet-mcp-starter.csproj):

* `<IsPackable>true</IsPackable>`
* `<PackAsTool>true</PackAsTool>`
* `<ToolCommandName>plane-mcp</ToolCommandName>`
* `<PackageId>PlaneMcpServer</PackageId>`
* `<PackageOutputPath>$(MSBuildProjectDirectory)\artifacts</PackageOutputPath>`

This configuration compiles the server into a reusable NuGet package that installs as a global executable (`plane-mcp`) on other developer machines or CI agents, pulling from an Azure Artifacts private package feed.

#### 1. Configure the Feed Credentials

The Azure Artifacts feed configuration is stored in [nuget.config](file:///F:/Projects/proof-box/AI-DataScience/dotnet-mcp-starter/nuget.config):

```xml
<packageSources>
  <add key="proof-box-feed-nuget" value="https://pkgs.dev.azure.com/proof-box/proof-box-frameworks/_packaging/proof-box-feed-nuget/nuget/v3/index.json" />
</packageSources>
```

#### 2. Package the Server

Run the `dotnet pack` command to compile and build the `.nupkg` archive:

```bash
dotnet pack dotnet-mcp-starter/dotnet-mcp-starter.csproj -c Release
```

This compiles the code and places the package inside the `dotnet-mcp-starter/artifacts` directory (e.g., `PlaneMcpServer.0.1.0.nupkg`).

#### 3. Push to Azure Artifacts

Use the `dotnet nuget push` command to publish the package to the feed defined in `nuget.config`:

```bash
dotnet nuget push dotnet-mcp-starter/artifacts/*.nupkg --source "proof-box-feed-nuget" --skip-duplicate
```

#### 4. Installing and Using the Global Tool

Once published, other developers or services can install the server globally:

```bash
# Install the tool
dotnet tool install -g PlaneMcpServer --source "proof-box-feed-nuget"

# Update to the latest version if already installed
dotnet tool update -g PlaneMcpServer --source "proof-box-feed-nuget"
```

Once installed, the server can be invoked from anywhere using the global command:

```bash
plane-mcp
```

#### 5. Sharing with Teammates (Installation & Configuration)

To share the MCP server with your team, teammates can install it directly from the private package feed and configure it in their desktop clients.

##### Step A: Install the Global Tool
Teammates must run the following command to download and install the server executable:

```bash
dotnet tool install -g PlaneMcpServer --source "proof-box-feed-nuget"
```

If they already have an older version installed, they can update it with:

```bash
dotnet tool update -g PlaneMcpServer --source "proof-box-feed-nuget"
```

##### Step B: Set the API Key Environment Variable
On Windows, teammates can set the `PLANE_API_KEY` at the user account level via PowerShell. Run the following command (replace `your-actual-api-key` with the key generated from the Plane Profile page):

```powershell
[Environment]::SetEnvironmentVariable('PLANE_API_KEY', 'your-actual-api-key', 'User')
```

> [!IMPORTANT]
> Running clients (like VS Code, Claude Code, or Claude Desktop) **must be restarted** after setting the environment variable in PowerShell to inherit the updated environment block.

##### Step C: Register in Client Configurations
Add the server registration to the client's configuration file (e.g., `%APPDATA%\Claude\claude_desktop_config.json` or `.mcp.json` at the project root):

```json
{
  "mcpServers": {
    "plane-mcp-server": {
      "command": "plane-mcp",
      "args": [],
      "env": {
        "BaseUrl": "https://api.plane.so/",
        "Workspace": "proof-box-workspace",
        "ProjectId": "95d2239e-5e3d-496e-a16f-25063d98f6d1",
        "PlaneApiKey": "${PLANE_API_KEY}"
      }
    }
  }
}
```

* **`env`**: Allows injecting server parameters without modifying the default `appsettings.json`.
* **`PlaneApiKey`**: Evaluates `${PLANE_API_KEY}` dynamically from the environment variables of the host machine at startup, keeping secrets secure.

### 5.2 Running Locally via Docker (HTTP Host)

You can containerize and run the HTTP MCP server (`dotnet-mcp-starter-http`) locally using Docker. The workspace includes a [Dockerfile](file:///F:/Projects/proof-box/AI-DataScience/dotnet-mcp-starter/Dockerfile) at the root level which compiles both projects and serves the HTTP transport on port `8080`.

#### 1. Build the Docker Image

Run the following command from the repository root directory (the folder containing both `Plane.Core` and `dotnet-mcp-starter-http`):

```bash
docker build -t plane-mcp-http .
```

#### 2. Run the Docker Container

Run the image, exposing port `8080` to your host system and passing the required configuration parameters as environment variables:

```bash
docker run -p 8080:8080 \
  -e PlaneApiKey="your-plane-api-key" \
  -e BaseUrl="https://api.plane.so/" \
  -e Workspace="your-workspace-slug" \
  -e ProjectId="your-project-id" \
  -e McpAccessKey="your-custom-header-secret" \
  plane-mcp-http
```

* **`McpAccessKey`**: A key that secures access to your HTTP endpoint. Clients must pass this as an `X-MCP-Key` header.

#### 3. Test the HTTP Server with MCP Inspector

You can test the running container via the browser-based MCP Inspector. Run the following command from your terminal:

```bash
npx @modelcontextprotocol/inspector
```

In the Inspector UI (typically `http://localhost:5173`):
1. Change the connection type from **Stdio** to **Streamable HTTP**.
2. Set the URL to: `http://localhost:8080/mcp/sse`
3. Under headers/meta, add the authorization header `X-MCP-Key` with the value of the `McpAccessKey` you passed to the container (e.g. `your-custom-header-secret`).
4. Click **Connect** and test the resource reads/tool calls.

#### 4. Client Registration for HTTP Server (Local Docker)

Once your container is running, you can connect your desktop clients to its HTTP endpoint.

##### Claude Desktop Configuration
Since Claude Desktop natively communicates over Standard I/O, you can bridge it to the local Docker HTTP server using the official `sse-client` runner via `npx`:

Open `%APPDATA%\Claude\claude_desktop_config.json` and add:

```json
{
  "mcpServers": {
    "plane-mcp-http": {
      "command": "npx",
      "args": [
        "-y",
        "@modelcontextprotocol/sse-client",
        "http://localhost:8080/mcp/sse"
      ],
      "env": {
        "X_MCP_KEY": "your-custom-header-secret"
      }
    }
  }
}
```

##### Claude Code Configuration
Claude Code supports HTTP endpoints directly. You can add it using the CLI command:

```bash
claude mcp add --transport http plane-mcp-http http://localhost:8080/mcp/sse
```

This registers the server in your configuration. To pass the required `X-MCP-Key` header, open the configuration file (e.g., `.mcp.json` or `~/.claude.json`) and append the `"headers"` block to the server definition:

```json
{
  "mcpServers": {
    "plane-mcp-http": {
      "url": "http://localhost:8080/mcp/sse",
      "headers": {
        "X-MCP-Key": "your-custom-header-secret"
      }
    }
  }
}
```

---

### 5.3 Azure Container App Deployment (Production HTTP/SSE)

You can deploy the containerized HTTP MCP server to **Azure Container Apps** for hosting in the cloud. This provides a secure, serverless environment to host the server for your entire team.

#### 1. Deployment Script (PowerShell / Azure CLI)

Execute the following script to register the necessary Azure resource providers, set up an Azure Container Registry (ACR), build the image, and deploy it to a Container App. 

Replace the configuration variables (`$PLANE_API_KEY`, `$MCP_ACCESS_KEY`, etc.) with your actual credentials:

```powershell
# Define settings
$LOCATION = "centralindia"
$RESOURCE_GROUP = "proof-box-centralindia-rg"
$ACR_NAME = "proofboxregistry"        # Must be globally unique (letters & numbers only)
$APP_ENV = "mcp-dev"
$APP_NAME = "plane-mcp-http"

# Secrets & Slugs
$PLANE_API_KEY = "your-plane-api-key"
$MCP_ACCESS_KEY = "your-mcp-access-key-guid-or-token"
$WORKSPACE_SLUG = "your-workspace-slug"
$PROJECT_ID = "your-project-id-guid"

# Register required resource providers
az provider register --namespace Microsoft.ContainerRegistry
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights

# 1. Create Resource Group (if it doesn't exist)
az group create --name $RESOURCE_GROUP --location $LOCATION

# 2. Create Azure Container Registry (ACR)
az acr create --name $ACR_NAME --resource-group $RESOURCE_GROUP --sku Basic --admin-enabled true

# 3. Create Container Apps Environment
az containerapp env create --name $APP_ENV --resource-group $RESOURCE_GROUP --location $LOCATION

# 4. Build and Push the image directly to ACR from the repo root
az acr build -t plane-mcp-http:latest -r $ACR_NAME .

# 5. Deploy the Container App
# The secrets are mapped to container secrets and loaded as environment variables.
az containerapp create `
  --name $APP_NAME `
  --resource-group $RESOURCE_GROUP `
  --environment $APP_ENV `
  --image "$ACR_NAME.azurecr.io/plane-mcp-http:latest" `
  --registry-server "$ACR_NAME.azurecr.io" `
  --registry-identity system `
  --target-port 8080 `
  --ingress external `
  --min-replicas 0 `
  --max-replicas 3 `
  --secrets planekey="$PLANE_API_KEY" mcpkey="$MCP_ACCESS_KEY" `
  --env-vars `
      BaseUrl="https://api.plane.so/" `
      Workspace="$WORKSPACE_SLUG" `
      ProjectId="$PROJECT_ID" `
      PlaneApiKey="secretref:planekey" `
      McpAccessKey="secretref:mcpkey"
```

#### 2. Retrieve the Public URL (FQDN)

To get the public hostname generated by Azure Container Apps, run:

```powershell
az containerapp show `
  --name $APP_NAME `
  --resource-group $RESOURCE_GROUP `
  --query "properties.configuration.ingress.fqdn" `
  -o tsv
```

This returns the URL, for example: `plane-mcp-http.gentlesmoke-0484edd1.centralindia.azurecontainerapps.io`.

Your final MCP server SSE connection endpoint will be:
`https://plane-mcp-http.gentlesmoke-0484edd1.centralindia.azurecontainerapps.io/mcp/sse`

#### 3. Updating Configurations (If Env Variables Change)

If you need to update any non-secret variables on the Container App later, use the `az containerapp update` command:

```powershell
az containerapp update `
  --name "plane-mcp-http" `
  --resource-group "proof-box-centralindia-rg" `
  --set-env-vars `
      BaseUrl="https://api.plane.so/" `
      Workspace="proof-box-workspace" `
      ProjectId="95d2239e-5e3d-496e-a16f-25063d98f6d1"
```

#### 4. Cost Optimization Tip (Delete ACR)

Azure Container Registry (ACR) incurs a cost of about $5/month even when inactive. Once the image is deployed to Azure Container Apps, you can safely delete the ACR if you want to avoid this cost (and instead deploy via Public Docker Hub for future updates):

```powershell
az acr delete --name $ACR_NAME --resource-group $RESOURCE_GROUP --yes
```

---

#### 5. Client Integration with Azure Container App (Cloud Endpoint)

To register and use your cloud-hosted MCP endpoint in your clients:

##### A. VS Code Copilot / Claude Chat Configuration (`.vscode/mcp.json`)

You can define both local and cloud servers in your `.vscode/mcp.json` file. The VS Code extension supports prompt inputs to avoid hardcoding secrets:

```json
{
  "servers": {
    "plane-local": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "dotnet-mcp-starter/dotnet-mcp-starter.csproj"]
    },
    "plane-cloud": {
      "type": "sse",
      "url": "https://<fqdn>.azurecontainerapps.io/mcp/sse",
      "headers": {
        "X-MCP-Key": "${input:mcpKey}"
      }
    }
  },
  "inputs": [
    {
      "id": "mcpKey",
      "type": "promptString",
      "description": "MCP Access Key",
      "password": true
    }
  ]
}
```

##### B. Claude Code CLI Configuration (`~/.claude.json` / `.mcp.json`)

Register the HTTP/SSE server using the transport option:

```bash
claude mcp add --transport http plane-cloud https://<fqdn>.azurecontainerapps.io/mcp/sse
```

Open the configuration file and append the authorization header to the server configuration block:

```json
{
  "mcpServers": {
    "plane-cloud": {
      "url": "https://<fqdn>.azurecontainerapps.io/mcp/sse",
      "headers": {
        "X-MCP-Key": "your-mcp-access-key"
      }
    }
  }
}
```

##### C. Claude Desktop Configuration (`claude_desktop_config.json`)

Bridge Claude Desktop over Standard I/O to the remote SSE endpoint using `sse-client`:

```json
{
  "mcpServers": {
    "plane-cloud": {
      "command": "npx",
      "args": [
        "-y",
        "@modelcontextprotocol/sse-client",
        "https://<fqdn>.azurecontainerapps.io/mcp/sse"
      ],
      "env": {
        "X_MCP_KEY": "your-mcp-access-key"
      }
    }
  }
}
```

##### D. Custom C# MCP SDK Client Integration

You can connect your own custom C# clients to the deployed endpoint using the `SseClientTransport` provided by the `ModelContextProtocol` library:

```csharp
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

await using var client = await McpClientFactory.CreateAsync(
    new SseClientTransport(new() {
        Endpoint = new Uri("https://<fqdn>.azurecontainerapps.io/mcp/sse"),
        AdditionalHeaders = new Dictionary<string, string> { 
            ["X-MCP-Key"] = "your-mcp-access-key" 
        }
    }));
```

---

---

## 6. Advanced Protocol Features (Deep Dive Reference)

`AddMcpServer()` returns an `IMcpServerBuilder`. Below is the documentation for major fluent methods and design strategies available in the ModelContextProtocol library.

### 6.1 Targeted Registration

Instead of scanning the whole assembly, you can register individual classes for explicit control:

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

---

### 6.2 Low-level Protocol Handlers

Bypass the attribute system entirely and handle MCP protocol requests manually. This is useful when your tools are dynamic (e.g. generated at runtime from a database schema).

Every handler receives a `RequestContext<TParams> ctx` and a `CancellationToken ct`.

| Handler | Key properties of `ctx.Params` |
| :--- | :--- |
| `WithListToolsHandler` | `Cursor` — Opaque pagination cursor |
| `WithCallToolHandler` | `Name` — Tool name; `Arguments` — `IDictionary<string, JsonElement>` |
| `WithReadResourceHandler` | `Uri` — The resource URI requested |
| `WithGetPromptHandler` | `Name` — Prompt name; `Arguments` — `IDictionary<string, string>` |

#### Parameter InputSchema (JSON Schema draft-07)

```csharp
private static readonly JsonElement CreateWorkItemSchema =
    JsonDocument.Parse("""
    {
      "type": "object",
      "properties": {
        "name":        { "type": "string", "description": "Short title" },
        "description": { "type": "string", "description": "Detailed description" },
        "stateId":     { "type": "string", "description": "UUID from plane://states" }
      },
      "required": ["name", "description", "stateId"]
    }
    """).RootElement.Clone();
```

#### Low-Level Server Integration Example

```csharp
builder.Services
    .AddMcpServer()
    .WithListToolsHandler(async (ctx, ct) =>
    {
        return new ListToolsResult 
        { 
            Tools = [new Tool { Name = "get_orders", Description = "Fetch orders", InputSchema = CreateWorkItemSchema }]
        };
    })
    .WithCallToolHandler(async (ctx, ct) =>
    {
        var toolName = ctx.Params?.Name ?? throw new McpException("Tool name is required");
        var args = ctx.Params?.Arguments ?? new Dictionary<string, JsonElement>();

        if (toolName == "get_orders")
        {
            var status = args["status"].GetString();
            return new CallToolResult
            {
                Content = [new TextContentBlock { Text = $"Fetched orders with status: {status}" }]
            };
        }
        throw new McpException($"Unknown tool: {toolName}");
    });
```

---

### 6.3 Prompts (List + Get)

A prompt is a named instruction template:

```csharp
builder.Services
    .AddMcpServer()
    .WithListPromptsHandler(async (ctx, ct) =>
    {
        return new ListPromptsResult
        {
            Prompts = [
                new Prompt {
                    Name = "CreateBugReport",
                    Description = "Generates a bug report",
                    Arguments = [new PromptArgument { Name = "title", Description = "Title", Required = true }]
                }
            ]
        };
    })
    .WithGetPromptHandler(async (ctx, ct) =>
    {
        var name = ctx.Params?.Name ?? throw new McpException("Prompt name required");
        var args = ctx.Params?.Arguments ?? new Dictionary<string, string>();

        if (name == "CreateBugReport")
        {
            return new GetPromptResult {
                Messages = [
                    new PromptMessage {
                        Role = Role.User,
                        Content = new TextContentBlock { Text = $"Create a bug in Plane named '{args["title"]}'." }
                    }
                ]
            };
        }
        throw new McpException($"Unknown prompt: {name}");
    });
```

---

### 6.4 Resource Templates

For resources with dynamic identifiers (e.g. `plane://work-items/{id}`), register templates:

```csharp
builder.Services
    .AddMcpServer()
    .WithListResourceTemplatesHandler(async (ctx, ct) =>
    {
        return new ListResourceTemplatesResult
        {
            ResourceTemplates = [
                new ResourceTemplate {
                    UriTemplate = "plane://work-items/{id}",
                    Name = "Work Item by ID",
                    MimeType = "application/json"
                }
            ]
        };
    })
    .WithReadResourceHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri ?? throw new McpException("URI required");
        if (uri.StartsWith("plane://work-items/"))
        {
            var id = uri["plane://work-items/".Length..];
            var json = await planeApi.GetWorkItemAsync(id, ct);
            return new ReadResourceResult {
                Contents = [new TextResourceContents { Uri = uri, Text = json, MimeType = "application/json" }]
            };
        }
        throw new McpException("Unknown resource");
    });
```

---

### 6.5 Scaling Handlers (Strategy Pattern)

Avoid a massive `switch` statement in low-level handlers by using the **Strategy Pattern**:

```csharp
public interface IMcpResourceHandler
{
    string UriPattern { get; }
    bool CanHandle(string uri);
    Task<ReadResourceResult> HandleAsync(string uri, CancellationToken ct);
}

// Register strategy classes in DI
builder.Services.AddSingleton<IMcpResourceHandler, StatesResourceHandler>();
builder.Services.AddSingleton<IMcpResourceHandler, WorkItemResourceHandler>();

builder.Services
    .AddMcpServer()
    .WithReadResourceHandler(async (ctx, ct) =>
    {
        var uri = ctx.Params?.Uri ?? throw new McpException("URI required");
        var handlers = ctx.Services!.GetRequiredService<IEnumerable<IMcpResourceHandler>>();
        var handler = handlers.FirstOrDefault(h => h.CanHandle(uri))
            ?? throw new McpException($"Unknown resource: {uri}");
        return await handler.HandleAsync(uri, ct);
    });
```

---

### 6.6 Rich Content Types (Images, Audio, Binary)

MCP results support multiple content blocks:
* **Images (`ImageContentBlock`)**: Return base64-encoded images.
* **Audio (`AudioContentBlock`)**: Return base64-encoded audio.
* **Binary Resources (`BlobResourceContents`)**: For non-textual files like PDF, ZIP, or PNG.

```csharp
// Image content block from a tool
return new CallToolResult
{
    Content = [
        new TextContentBlock { Text = "Burndown chart:" },
        new ImageContentBlock { Data = Convert.ToBase64String(pngBytes), MimeType = "image/png" }
    ]
};
```

---

### 6.7 Cursor-based Pagination

MCP list endpoints support pagination via `Cursor` / `NextCursor` strings:

```csharp
builder.Services
    .AddMcpServer()
    .WithListToolsHandler(async (ctx, ct) =>
    {
        var currentCursor = ctx.Params?.Cursor; // Null on first call
        var (tools, nextCursor) = await configService.GetToolsPageAsync(currentCursor, 25, ct);

        return new ListToolsResult { Tools = tools, NextCursor = nextCursor };
    });
```

---

### 6.8 Resource Subscriptions

Allows clients to subscribe to updates. When data changes, push a notification:

```csharp
builder.Services
    .AddMcpServer()
    .WithSubscribeToResourcesHandler(async (ctx, ct) => {
        subscriptions.Add(ctx.Params!.Uri);
        return new EmptyResult();
    });

// Push notification when resources are updated:
await mcpServer.SendNotificationAsync("notifications/resources/updated", new { uri = "plane://work-items" }, ct);
```

---

### 6.9 Completion Handlers (Autocomplete)

Provides autocomplete suggestions as the user types arguments:

```csharp
builder.Services
    .AddMcpServer()
    .WithCompleteHandler(async (ctx, ct) =>
    {
        var refName = ctx.Params?.Ref.Name;
        var argName = ctx.Params?.Argument.Name;
        var partial = ctx.Params?.Argument.Value;

        if (refName == "CreateBugReport" && argName == "stateId")
        {
            var matches = await planeApi.GetStateMatchesAsync(partial, ct);
            return new CompleteResult { Completion = new Completion { Values = matches, HasMore = false } };
        }
        return new CompleteResult { Completion = new Completion { Values = [] } };
    });
```

---

### 6.10 Middleware Filters (Auth, Tracing)

Implement cross-cutting logic using DI-resolved filters:
* **`IMcpMessageFilter`**: Intercepts all inbound messages (requests + notifications).
* **`IMcpRequestFilter`**: Intercepts requests that expect a response.

```csharp
builder.Services
    .AddMcpServer()
    .WithRequestFilters(f => f.Add<ApiKeyRequestFilter>());

public class ApiKeyRequestFilter(IConfiguration config) : IMcpRequestFilter
{
    public async Task OnRequestAsync(IMcpRequestFilterContext ctx, Func<Task> next)
    {
        if (ctx.Request.Method == "tools/call")
        {
            var key = ctx.Request.Params?.RootElement.GetProperty("_meta").GetProperty("x-mcp-key").GetString();
            if (key != config["McpAccessKey"])
            {
                ctx.Abort(new McpException("Unauthorized"));
                return;
            }
        }
        await next();
    }
}
```

---

### 6.11 Protocol-Level Logging Control

Let clients dynamically control server log verbosity via JSON-RPC:

```csharp
builder.Services
    .AddMcpServer()
    .WithSetLoggingLevelHandler(async (ctx, ct) =>
    {
        var level = ctx.Params?.Level ?? "info";
        // Modify your logging framework level switch here
        return new EmptyResult();
    });
```

---

### 6.12 Custom Stream Transports (TCP, Named Pipes)

Skip Standard I/O streams and bind to raw TCP sockets or Named Pipes:

```csharp
// TCP Socket Host Example
var listener = new TcpListener(IPAddress.Loopback, 9000);
listener.Start();
using var client = await listener.AcceptTcpClientAsync();
var stream = client.GetStream();

builder.Services
    .AddMcpServer()
    .WithStreamServerTransport(stream, stream);
```

---

## 7. Client Behavior & Advanced Configuration Reference

### 7.1 Tools vs. Resources Across Clients

How an LLM accesses resources depends heavily on the client framework:
* **Claude Code**: Wraps resource reads inside a built-in tool (`ReadMcpResourceTool`), enabling Claude to fetch `plane://states` autonomously.
* **VS Code Copilot**: Does **not** auto-invoke resources. You must manually attach the resource context using the **Add Context (📎) → MCP Resources** menu.

> [!TIP]
> If a client does not support resources natively, consider exposing a tool named `list_states` as a fallback.

---

### 7.2 MCP Sampling (Client LLM Loopback)

Sampling is the process where the MCP server requests the client's LLM to generate content on its behalf.

```
[User Request] 
      │
      ▼
┌───────────┐         AutoDescribeWorkItem         ┌───────────┐
│           │ ───────────────────────────────────> │           │
│           │                                      │           │
│    MCP    │   sampling/createMessage Request     │    MCP    │
│  Client   │ <─────────────────────────────────── │  Server   │
│  (LLM)    │                                      │           │
│           │ ───────────────────────────────────> │           │
│           │   sampling/createMessage Response    │           │
└───────────┘          (Generated Description)     └───────────┘
                                                         │
                                                         ▼
                                                   ┌───────────┐
                                                   │ Plane API │
                                                   └───────────┘
```

The server calls `SampleAsync` to invoke the sampling payload:

```csharp
var sample = await server.SampleAsync(new CreateMessageRequestParams
{
    Messages = [
        new SamplingMessage { Role = Role.User, Content = [new TextContentBlock { Text = "Prompt details..." }] }
    ],
    MaxTokens = 150
}, ct);
```

#### Understanding Content Block Fields: `Text`, `Annotations`, and `Meta`

* **`Text`**: The instruction text processed by the LLM.
* **`Annotations`**: Hints passed to the client (e.g. `Audience = [Role.Assistant]` for model-only info, or `Priority` from `0.0` to `1.0` for context trimming).
* **`Meta` (`_meta`)**: Free-form metadata passed to the client app logic (ignored by default clients, but visible in MCP Inspector or custom clients).

---

### 7.3 Key Access & Authentication Security

Only the **server process** reads `PlaneApiKey` to make authenticated HTTPS requests to Plane.so. The client (e.g. Claude Desktop) never sees this key. 

For the HTTP Host, access is guarded via a timing-attack resistant middleware comparing the `X-MCP-Key` header using `CryptographicOperations.FixedTimeEquals`.

---

### 7.4 Configuration Precedence

Properties are evaluated in the following order:

```
appsettings.json  →  User Secrets  →  Environment Variables
   (checked-in)        (local dev)        (highest priority)
```

Values are overridden per key. Setting a `Workspace` environment variable will not alter `BaseUrl` loaded from `appsettings.json`.

---

### 7.5 App Context vs. Working Directory

`SetBasePath(AppContext.BaseDirectory)` anchors file resolution to the assembly output folder, **not** the directory where the user executes the command. To configure the server locally, developers should leverage environment variables or user secrets instead of local `appsettings.json` overrides.

---

### 7.6 NuGet Tool Packaging Behavior

When packaged as a .NET Global Tool (`IsPackable=true`, `PackAsTool=true`), `appsettings.json` is packaged inside `tools/net10.0/any/appsettings.json`. 

> [!WARNING]
> Keep `appsettings.json` clean of sensitive configurations or dynamic project/workspace keys before publishing the package.

---

### 7.7 Environment Variables in Client Configs

For team setups, populate parameters directly inside the MCP client's configuration (`.mcp.json` / `mcp.json`):

#### Claude Code (`.mcp.json`):
```json
"env": {
  "BaseUrl": "https://api.plane.so/",
  "Workspace": "your-workspace-slug",
  "ProjectId": "your-project-id",
  "PlaneApiKey": "${PLANE_API_KEY}"
}
```
`${PLANE_API_KEY}` is replaced dynamically by Claude Code from the host system environment during process execution.

#### VS Code (`.vscode/mcp.json`):
```json
"env": {
  "BaseUrl": "https://api.plane.so/",
  "Workspace": "your-workspace-slug",
  "ProjectId": "your-project-id",
  "PlaneApiKey": "${input:planeApiKey}"
}
```
VS Code prompts the user to input the API key once and caches it securely.

---

### 7.8 Setting & Inspecting Environment Variables in Windows

Persist environment variables to the registry (User level) so they survive reboots and are inherited by terminal sessions and IDEs:

```powershell
# Write to HKCU:\Environment
[Environment]::SetEnvironmentVariable('PLANE_API_KEY','your-key-here','User')

# Verify the variable
[Environment]::GetEnvironmentVariable('PLANE_API_KEY','User')

# Load the new variable into the current terminal session without restarting
$env:PLANE_API_KEY = (Get-ItemPropertyValue -Path 'HKCU:\Environment' -Name 'PLANE_API_KEY')
```

> [!IMPORTANT]
> Running applications (like VS Code or Claude Code) must be restarted completely after modifying registry environment variables to inherit the updated environment blocks.

---

### 7.9 Stdio vs. HTTP Configuration Differences

The HTTP server (`dotnet-mcp-starter-http`) uses standard ASP.NET Core configuration layers and resolves files relative to the host's **content root**. Note that user secrets are only loaded during **Development** mode in ASP.NET Core hosts.

---

### 7.10 Stateless vs. Stateful HTTP MCP

In Model Context Protocol (MCP) servers utilizing the HTTP transport layer (specifically via the `ModelContextProtocol.AspNetCore` integration), there are two primary operational paradigms: **Stateless** and **Stateful** (with Server-Sent Events).

#### Comparison Table

| Feature | Stateful Mode (`Stateless = false`) | Stateless Mode (`Stateless = true`) |
| :--- | :--- | :--- |
| **Endpoint Routes** | Maps `GET /mcp/sse` and `POST /mcp/message?sessionId=...` | Maps `POST /mcp` directly |
| **Transport** | Server-Sent Events (SSE) for streaming client responses | Standard request-response HTTP |
| **Session Lifetime** | Managed in-memory, subject to idle timeouts & count limits | Per-request lifecycle (short-lived server instances) |
| **Horizontal Scaling** | Requires sticky sessions (session affinity) or session migration stores | Scales horizontally seamlessly out of the box |
| **Callbacks & Sampling** | Supported (server can push `sampling/createMessage` requests to client) | Unsupported (calls to `SampleAsync` fail gracefully) |
| **Client Support** | Compatible with older stateful clients (e.g. `sse-client`) | Requires clients that support stateless Streamable HTTP |

#### How it Works (Under the Hood)

* **Stateful HTTP (SSE):**
  1. The client establishes a persistent HTTP GET connection to `/mcp/sse`. The server creates a unique `SessionId` and retains it in an in-memory session manager.
  2. The server uses this open SSE stream to push JSON-RPC messages and notifications to the client.
  3. The client sends JSON-RPC tool/resource requests using HTTP POST to `/mcp/message?sessionId=<id>`. The server processes it, matches the session, and writes the response back to the client's SSE stream.
  
* **Stateless HTTP (Streamable HTTP):**
  1. The client initiates a single HTTP POST request to `/mcp` containing the JSON-RPC request payload.
  2. The server creates a transient, short-lived `McpServer` instance for the request duration, processes the payload (e.g., executes the tool), and immediately returns the JSON-RPC response in the HTTP response body.
  3. No session state is retained in-memory on the server.

#### Advantages of Stateless MCP
* **Scale and Resilience:** Ideal for cloud-native platforms like Azure Container Apps, Kubernetes, or serverless functions. Requests can hit any instance of the server without requiring complex sticky-session routing or a shared Redis session store.
* **Simplified Infrastructure:** Zero resources are consumed tracking idle sessions. Eliminates constraints like `MaxIdleSessionCount` and `IdleTimeout`.
* **Reliability:** Eliminates handshake issues, session timeout disconnections, or transport reconnections failing due to missing `Mcp-Session-Id` headers.

#### Drawbacks of Stateless MCP
* **No Server-to-Client Requests:** In stateless mode, the server cannot make out-of-band requests back to the client. This means **MCP Sampling** (such as the `AutoDescribeWorkItem` tool calling `SampleAsync` to ask the client LLM to generate descriptions) is disabled.
* **No Resource Subscriptions:** Clients cannot subscribe to resource updates because there is no persistent communication channel to push notifications.

