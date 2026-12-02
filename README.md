# ShoppingList

A small shopping list demo app. Its **main aim is to show how to add an MCP (Model Context Protocol) server on top of an existing Web API**, so the same application logic is reachable from REST, the Blazor UI and AI agents.

## Aim

- Expose a .NET Web API over **REST** and **MCP** (`/mcp`) using the *same* handlers, with no duplicated logic.
- Show **CQS** and **vertical slicing** in a minimal API.
- Show a decoupled Blazor UI, orchestrated with **.NET Aspire**.
- Show unit and integration tests, including tests that drive the API through an MCP client.
- Add and use **Scalar UI**, the replacement for Swagger UI, which is also pretty nice for testing your MCP servers.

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

The `global.json` in the root switches `dotnet test` to the Microsoft.Testing.Platform runner, which xUnit v3 needs on the .NET 11 SDK. Without it, `dotnet test` fails on this setup.

### Test conventions

- Test names follow `When_Action_Expect_Result` (e.g. `When_CreatingListWithEmptyName_Expect_ValidationError`).
- Plain xUnit `Assert` is used instead of an assertion library such as Shouldly, purely for simplicity.
- Some tests have assertions, then another action (Act), then more assertions. This is not recommended for production code. It is kept here for simplicity and only to demonstrate something completely different.

## C# 15 features

I used a few C# 15 features in this demo. Some of them might feel a bit unnatural here, and I know that. The reality is that I wanted to try them out. Not every feature needs a perfect use case to be worth experimenting with.

### Closed hierarchy

`Error` is a `closed` record with two subtypes, `NotFoundError` and `ValidationError`. Because the compiler knows every possible subtype, the `switch` that maps an error to an HTTP status code needs no default arm. If someone adds a third error type, the compiler tells them where the switch must change instead of silently falling into a catch-all. Before, this was an `ErrorKind` enum with a `_` arm.

### Union types

`Result` and `Result<T>` are `union` types: a result is either a value or an `Error`, and it converts implicitly from both, so a handler can just `return data;` or `return Error.NotFound(...)`. This replaced two hand-written classes with private fields and implicit operators. The catch is that the union already has its own `Value` member, so the typed accessor is called `Data`, which reads a bit less naturally than `Value`.

### Collection expression arguments

`GetLists` builds its result with `[with(capacity: all.Count), .. all.Select(...)]`, which sets the list capacity up front so it doesn't grow while being filled. Honestly, this is the least natural one: for a handful of shopping lists the difference is nothing, and the old `.ToList()` was just as readable. It is here because the feature exists, and it needs an explicit type (`List<T>`) because the expression has no natural type there.

## Going further: DDD

This demo deliberately does not take a DDD approach, **for simplicity**. The handlers load and change the in-memory entities directly through the store, and the saving happens inside the handler. That is fine for a demo about MCP, but it mixes business rules and persistence in one place.

If you want to go in that direction, this is what I would recommend:

- **Domain model:** a `ShoppingList` aggregate root with `ShoppingItem` as a child entity, only reachable through the root. Value objects like `ListName`, `ItemName` and `Quantity` enforce the invariants, and the aggregate exposes behaviour (`Rename`, `AddItem`, `SetItemBought`...) with private setters.
- **Persistence:** an `IShoppingListRepository` that only deals in aggregates, and an `IUnitOfWork` as the single place where saving happens.
- **Handlers never save:** a command handler loads the aggregate, calls one domain method and returns a `Result`. A decorator around every command handler commits on success, so REST and MCP get the same behaviour for free.
- **Queries stay CQS:** they use a read-only store that returns DTOs directly and never load aggregates.
- **Vertical slices stay as they are.**

### Two decisions to make

**Domain events.** You can dispatch them in-process after the commit (for example `ItemBought` updating a projection), which shows the full pattern but adds a dispatcher and more code. Or you can raise them on the aggregate and not consume them yet, which is simpler and lets you add the dispatcher later. The cost is that the events look unused for now.

**Ids.** Strongly typed ids (`ListId`, `ItemId`) give compile-time safety, so you can't pass an item id where a list id is expected, but they need mapping at the REST, MCP and DTO boundaries. Plain `Guid` means less code and nothing to convert, but no protection against mixing them up.

My recommendation for a real DDD setup is dispatched events and strongly typed ids. For a demo, the simpler options are enough. The important thing is to know what you are building and why.

## What this demo is not

This is a demo, so some things were left out on purpose: the data is in memory, and there is no authentication on the REST endpoints or on `/mcp`. Treat it as a starting point for experiments, not as production code.