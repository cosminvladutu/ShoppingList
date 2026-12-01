using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Items.UpdateItem;

public sealed record UpdateItemCommand(Guid ListId, Guid ItemId, string Name, int Quantity);

public sealed class UpdateItemHandler(InMemoryShoppingListStore store) : ICommandHandler<UpdateItemCommand, ShoppingItemDto>
{
    public ValueTask<Result<ShoppingItemDto>> HandleAsync(UpdateItemCommand command, CancellationToken cancellationToken)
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

            if (list.Items.FirstOrDefault(i => i.Id == command.ItemId) is not { } item)
            {
                return Errors.ItemNotFound(command.ItemId);
            }

            item.Name = command.Name;
            item.Quantity = command.Quantity;
            return item.ToDto();
        });
        return ValueTask.FromResult(result);
    }
}

public static class UpdateItemEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapUpdateItem()
        {
            app.MapPut("/api/lists/{id:guid}/items/{itemId:guid}", async (Guid id, Guid itemId, UpdateItemRequest request, ICommandHandler<UpdateItemCommand, ShoppingItemDto> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new UpdateItemCommand(id, itemId, request.Name, request.Quantity), ct)).ToHttp(Results.Ok))
                .WithName("UpdateItem")
                .WithTags("Items")
                .WithSummary("Update an item")
                .WithDescription("Changes the name and quantity of an item. The bought state is not affected.")
                .Produces<ShoppingItemDto>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class UpdateItemTool
{
    [McpServerTool(Name = "update_item", Idempotent = true)]
    [Description("Change the name and quantity of an item and return the updated item.")]
    public static async Task<ShoppingItemDto> UpdateItem(
        [Description("Id of the shopping list.")] Guid listId,
        [Description("Id of the item.")] Guid itemId,
        [Description("New item name (1-100 characters).")] string name,
        [Description("New quantity, at least 1.")] int quantity,
        ICommandHandler<UpdateItemCommand, ShoppingItemDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new UpdateItemCommand(listId, itemId, name, quantity), ct)).GetValueOrThrow();
}
