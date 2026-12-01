using Scalar.AspNetCore;
using ShoppingList.Api.Features;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Shopping List API";
        document.Info.Description = "Demo shopping list API exposed over REST and MCP (/mcp).";
        return Task.CompletedTask;
    }));
builder.Services.AddShoppingListFeatures();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithShoppingListTools();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapShoppingListApi();
app.MapMcp("/mcp");

app.Run();

public partial class Program;
