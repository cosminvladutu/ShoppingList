using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Items.AddItem;

public sealed record AddItemCommand(Guid ListId, string Name, int Quantity);

public sealed class AddItemHandler(InMemoryShoppingListStore store) : ICommandHandler<AddItemCommand, ShoppingItemDto>
{
    public ValueTask<Result<ShoppingItemDto>> HandleAsync(AddItemCommand command, CancellationToken cancellationToken)
    {
        if ((Validation.ValidateName(command.Name) ?? Validation.ValidateQuantity(command.Quantity)) is { } error)
        {
            return ValueTask.FromResult<Result<ShoppingItemDto>>(error);
        }

        var result = store.Write<Result<ShoppingItemDto>>(all =>
        {
            if (all.FirstOrDefault(l => l.Id == command.ListId) is not { } list)
            {
                return Errors.ListNotFound(command.ListId);
            }

            var item = new ShoppingItemEntity { Name = command.Name, Quantity = command.Quantity };
            list.Items.Add(item);
            return item.ToDto();
        });
        return ValueTask.FromResult(result);
    }
}

public static class AddItemEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapAddItem()
        {
            app.MapPost("/api/lists/{id:guid}/items", async (Guid id, AddItemRequest request, ICommandHandler<AddItemCommand, ShoppingItemDto> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new AddItemCommand(id, request.Name, request.Quantity), ct))
                        .ToHttp(item => Results.CreatedAtRoute("GetListById", new { id }, item)))
                .WithName("AddItem")
                .WithTags("Items")
                .WithSummary("Add an item to a list")
                .WithDescription("Adds an item to a shopping list. The name is required (at most 100 characters) and the quantity must be at least 1.")
                .Produces<ShoppingItemDto>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class AddItemTool
{
    [McpServerTool(Name = "add_item")]
    [Description("Add an item to a shopping list and return the created item.")]
    public static async Task<ShoppingItemDto> AddItem(
        [Description("Id of the shopping list.")] Guid listId,
        [Description("Item name (1-100 characters).")] string name,
        [Description("Quantity, at least 1.")] int quantity,
        ICommandHandler<AddItemCommand, ShoppingItemDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new AddItemCommand(listId, name, quantity), ct)).GetValueOrThrow();
}
