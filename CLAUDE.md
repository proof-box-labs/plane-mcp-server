# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A .NET 10 MCP (Model Context Protocol) server that integrates with the [Plane](https://plane.so) project management API. It exposes Plane operations as MCP tools, resources, and prompts so Claude and other MCP clients can manage work items via natural language.

The solution (`dotnet-plane-mcp.sln`) has three projects: a shared core library, a stdio-transport server, and an HTTP-transport server.

## Commands

```bash
# Build entire solution
dotnet build

# Run the stdio MCP server
dotnet run --project dotnet-mcp-starter/dotnet-mcp-starter.csproj

# Run the HTTP MCP server (listens on http://localhost:5124)
dotnet run --project dotnet-mcp-starter-http/dotnet-mcp-starter-http.csproj

# Test interactively with MCP Inspector (stdio)
npx @modelcontextprotocol/inspector dotnet run --project "dotnet-mcp-starter/dotnet-mcp-starter.csproj"
```

The stdio server reserves stdout for MCP JSON-RPC messages — all logs go to stderr. Never write to stdout in that host.

## Configuration

Required config values: `PlaneApiKey`, `BaseUrl`, `Workspace`, `ProjectId`. Resolution order: `appsettings.json` → user secrets → environment variables. Startup throws `InvalidOperationException` if any value is missing.

`appsettings.json` holds the non-secret values. Store the API key in user secrets:

```bash
dotnet user-secrets set "PlaneApiKey" "<your-api-key>" --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
```

The HTTP server additionally supports an optional `McpAccessKey` config value. When set, a middleware guard requires an `X-MCP-Key: <value>` header on every request.

## Architecture

### Projects

| Project | Type | Role |
|---|---|---|
| `Plane.Core/` | Class library | All MCP surface area + Plane HTTP client |
| `dotnet-mcp-starter/` | Console app | Stdio transport host |
| `dotnet-mcp-starter-http/` | ASP.NET Core | HTTP transport host, serves `/mcp` |

Both host projects do the same DI setup (register `IHttpClientFactory` + `PlaneApiService` singleton, validate config) and then call `WithToolsFromAssembly()` / `WithPromptsFromAssembly()` / `WithResourcesFromAssembly()` which auto-discover all MCP classes in `Plane.Core`. The HTTP host uses `ModelContextProtocol.AspNetCore` instead of `ModelContextProtocol`.

### Plane.Core files

| File | Role |
|---|---|
| `PlaneApiService.cs` | HTTP client wrapper. `CreateClient()` sets the `X-API-Key` auth header. All endpoints hit `/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/`. `GetWorkItemsAsync()` follows `next` pagination links to return all pages. All methods return raw JSON strings. Constructor-injected with `ILogger<PlaneApiService>`. |
| `PlaneTools.cs` | Write operations only: `CreateWorkItem`, `UpdateWorkItem`, `DeleteWorkItem`. Each wraps its service call in `try/catch` and returns a structured error string rather than throwing. Receives `ILogger<PlaneTools>` as a method parameter. |
| `PlaneResources.cs` | Read-only data at `plane://states`, `plane://work-items`, and `plane://work-items/{id}`. Parses and reshapes the raw API response, returning only `id`, `name`, `state`/`color`, and `description` fields. Receives `ILogger` (non-generic) as a method parameter — `static` classes cannot be used as `ILogger<T>` type arguments. |
| `PlanePrompts.cs` | Named workflows: `CreateBugReport` auto-discovers the "Bug" state ID and returns an instruction string for the client to act on. `SprintStandup` filters work items to "In Progress"/"In Review" states and returns a markdown summary. Prompts return instruction strings — they do not directly call tools. Receives `ILogger` as a method parameter (same static-class reason as above). |

### MCP auto-discovery

`[McpServerToolType]` / `[McpServerResourceType]` / `[McpServerPromptType]` mark classes; `[McpServerTool]` / `[McpServerResource]` / `[McpServerPrompt]` mark their methods. The framework resolves DI-registered types (like `PlaneApiService` and `ILogger<T>`) from method parameters automatically; remaining parameters come from the MCP client call.

### Logging

All logging uses `Microsoft.Extensions.Logging` — the same API as standard .NET APIs. Logs are routed to stderr (never stdout) to keep the stdio JSON-RPC channel clean.

- **`PlaneApiService`** — `ILogger<PlaneApiService>` injected via constructor. Logs `Debug` for HTTP request URLs and response sizes, `Information` for write operations (create/update/delete) and pagination totals.
- **`PlaneTools`** — `ILogger<PlaneTools>` as a method parameter. Logs `Information` on tool entry/exit, `Error` (with exception) in every catch block.
- **`PlaneResources`** / **`PlanePrompts`** — `ILogger` (non-generic) as a method parameter. Resources log at `Debug`; prompts log at `Information`, with `Warning` when an expected state (e.g. "Bug") is not found.

To see logs: MCP Inspector stderr panel, VS Code Output → `plane-mcp-server`, or run `dotnet run` directly in a terminal (stderr appears inline). To capture only logs: `dotnet run 2>server.log`.

## VS Code Integration

`.vscode/mcp.json` registers this server as `plane-mcp-server` using `dotnet run` against the stdio project. Run **"MCP: Restart Server"** from the Command Palette after changing tool or resource signatures.
