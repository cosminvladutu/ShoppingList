# ShoppingList

A small shopping list demo app. Its **main aim is to show how to add an MCP (Model Context Protocol) server on top of an existing Web API**, so the same application logic is reachable from REST, the Blazor UI and AI agents.

## Aim

- Expose a .NET Web API over **REST** and **MCP** (`/mcp`) using the *same* handlers, with no duplicated logic.
- Show **CQS** and **vertical slicing** in a minimal API.
- Show a decoupled Blazor UI, orchestrated with **.NET Aspire**.
- Show unit and integration tests, including tests that drive the API through an MCP client.

Features: create, rename and delete lists; add, edit, remove items; mark items as bought.

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 11, C# (preview/15 language version) |
| Backend | ASP.NET Core minimal API, in-memory store |
| MCP | [`ModelContextProtocol.AspNetCore`](https://github.com/modelcontextprotocol/csharp-sdk), streamable HTTP transport |
| API docs | `Microsoft.AspNetCore.OpenApi` + Scalar UI |
| UI | Blazor Web App (interactive server), decoupled from the API via a typed `HttpClient` |
| Orchestration | .NET Aspire (AppHost, service discovery, OpenTelemetry, health checks) |
| Tests | xUnit v3, `Microsoft.AspNetCore.Mvc.Testing`, MCP client |

## Structure

```
src/
  ShoppingList.Api              Web API + MCP server
    Common/                     Result, handler interfaces, validation
    Features/Lists|Items/<Slice>/   one file per slice: command/query, handler, endpoint, MCP tool
    Persistence/                in-memory store
  ShoppingList.Contracts        DTOs shared by API and UI
  ShoppingList.Web              Blazor UI
  ShoppingList.ServiceDefaults  Aspire defaults (telemetry, health, resilience)
  ShoppingList.AppHost          Aspire orchestration
tests/
  ShoppingList.Api.UnitTests         handler tests
  ShoppingList.Api.IntegrationTests  REST, OpenAPI and MCP tests
```

Architecture notes:
- **CQS**: queries never mutate; commands return only a result or the created DTO.
- **Vertical slices**: each feature folder holds everything for that use case, including its REST endpoint and MCP tool.
- Tests are named `When_Action_Expect_Result`.

## Run

Requires the .NET 11 SDK.

```powershell
dotnet run --project src\ShoppingList.AppHost
```

Open the Aspire dashboard URL printed in the console, then use the `web` and `api` endpoints.

| Where | URL (on the `api` endpoint) |
|---|---|
| Scalar docs | `/scalar` |
| OpenAPI document | `/openapi/v1.json` |
| MCP server | `/mcp` |

## OpenAPI

Uses the built-in `Microsoft.AspNetCore.OpenApi` (no Swashbuckle/Swagger). The document is served at `/openapi/v1.json`, with Scalar as the UI at `/scalar`. Note that `/swagger` does not exist.

## Aspire

Aspire 17 differs from older templates. `Aspire.AppHost.Sdk` 17.0.0 and `AddProject<T>()` are obsolete (ASPIRE012), so the AppHost uses the plain `Microsoft.NET.Sdk` with `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet`, and registers projects via `AddDotnetProject(name, path)` instead of `AddProject<Projects.X>()`.

## MCP

Tools: `get_lists`, `get_list`, `create_list`, `rename_list`, `delete_list`, `add_item`, `update_item`, `set_item_bought`, `remove_item`.

Example client config (VS Code `mcp.json`):

```json
{ "servers": { "shopping-list": { "type": "http", "url": "http://localhost:<api-port>/mcp" } } }
```

## Test

```powershell
dotnet test
```

### Test conventions

- Test names follow `When_Action_Expect_Result` (e.g. `When_CreatingListWithEmptyName_Expect_ValidationError`).
- Plain xUnit `Assert` is used instead of an assertion library such as Shouldly, purely for simplicity.
- Some tests have assertions, then another action (Act), then more assertions. This is not recommended for production code. It is kept here for simplicity and only to demonstrate something completely different.
