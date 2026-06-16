# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A .NET 10 MCP (Model Context Protocol) server that integrates with the [Plane](https://plane.so) project management API. It exposes Plane operations as MCP tools, resources, and prompts so Claude and other MCP clients can manage work items via natural language.

## Commands

```bash
# Build
dotnet build

# Run the MCP server (stdio mode)
dotnet run --project dotnet-mcp-starter/dotnet-mcp-starter.csproj

# Test interactively with MCP Inspector
npx @modelcontextprotocol/inspector dotnet run --project "dotnet-mcp-starter/dotnet-mcp-starter.csproj"
```

The server uses stdio transport — stdout is reserved for MCP JSON-RPC messages and must not receive any other output. All logs go to stderr.

## Configuration

`appsettings.json` holds non-secret config (`BaseUrl`, `Workspace`, `ProjectId`). The API key is stored in .NET user secrets:

```bash
dotnet user-secrets init --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
dotnet user-secrets set "PlaneApiKey" "<your-api-key>" --project dotnet-mcp-starter/dotnet-mcp-starter.csproj
```

Config resolution order: `appsettings.json` → user secrets → environment variables. The server throws `InvalidOperationException` at startup if any required value is missing.

## Architecture

Two projects:

- **`dotnet-mcp-starter/`** — entry point only. `Program.cs` bootstraps the .NET Generic Host, wires DI, configures logging to stderr, and starts the MCP server with `WithStdioServerTransport().WithToolsFromAssembly()`. `PlaneApiService` is registered as a singleton with constructor-injected config values read from `appsettings.json` / user secrets.
- **`Plane.Core/`** — all MCP surface area and the HTTP service.

### Plane.Core files

| File | Role |
|---|---|
| `PlaneApiService.cs` | HTTP client wrapper. `CreateClient()` centralises auth (`X-API-Key` header). All methods return raw JSON strings from the Plane REST API. All endpoints use `/api/v1/workspaces/{workspace}/projects/{projectId}/work-items/`. |
| `PlaneTools.cs` | Write operations only (`CreateWorkItem`, `UpdateWorkItem`, `DeleteWorkItem`). Each tool wraps its service call in `try/catch` and returns a structured error string instead of throwing. |
| `PlaneResources.cs` | Read-only data exposed by URI: `plane://states`, `plane://work-items`, `plane://work-items/{id}`. Clients fetch these to give Claude context before calling tools. |
| `PlanePrompts.cs` | Reusable instruction templates (`CreateBugReport`, `SprintStandup`) that orchestrate tools and resources into a named workflow. |

### MCP auto-discovery

`WithToolsFromAssembly()` scans for `[McpServerToolType]`, `[McpServerResourceType]`, and `[McpServerPromptType]` classes. DI-registered types (e.g., `PlaneApiService`) are injected into method parameters automatically; remaining parameters come from the MCP client call.

## VS Code Integration

`.vscode/mcp.json` registers this server as `plane-mcp-server` using `dotnet run` as the stdio command. Run **"MCP: Restart Server"** from the Command Palette after rebuilding if tool or resource signatures change.
