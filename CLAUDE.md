# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A .NET 10 MCP (Model Context Protocol) server that integrates with the [Plane](https://plane.so) project management API. It exposes Plane operations as MCP tools so Claude and other MCP clients can manage work items via natural language.

## Commands

```bash
# Build
dotnet build

# Run the MCP server directly (for testing)
dotnet run --project dotnet-mcp-starter.csproj
```

The server uses stdio transport — stdout is reserved for MCP JSON-RPC messages and must not receive any other output. All logs go to stderr.

## Configuration

`appsettings.json` holds non-secret config (`BaseUrl`, `Workspace`, `ProjectId`). The API key is stored in .NET user secrets:

```bash
dotnet user-secrets set "PlaneApiKey" "<your-api-key>"
```

Config resolution order: `appsettings.json` → user secrets → environment variables. The server throws `InvalidOperationException` at startup if any required value is missing.

## Architecture

Three files form the full server:

- **`Program.cs`** — bootstraps the .NET Generic Host, wires DI, configures logging to stderr, and starts the MCP server with `WithStdioServerTransport().WithToolsFromAssembly()`.
- **`PlaneApiService.cs`** — HTTP client wrapper around the Plane REST API. Authenticates via `X-API-Key` header. Methods: `GetProjectStatesAsync()`, `CreateWorkItemAsync()`.
- **`PlaneTools.cs`** — MCP tool definitions. The class is decorated with `[McpServerToolType]`; each static method decorated with `[McpServerTool]` is auto-discovered by `WithToolsFromAssembly()`. Tool parameters receive DI-injected services (e.g., `PlaneApiService`) alongside caller-provided arguments.

## VS Code Integration

`.vscode/mcp.json` registers this server as `plane-mcp-server` using `dotnet run` as the stdio command. Rebuild before reconnecting if tool signatures change.
