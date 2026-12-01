using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;

namespace ShoppingList.Api.Features.Items.RemoveItem;

public sealed record RemoveItemCommand(Guid ListId, Guid ItemId);

public sealed class RemoveItemHandler(InMemoryShoppingListStore store) : ICommandHandler<RemoveItemCommand>
{
    public ValueTask<Result> HandleAsync(RemoveItemCommand command, CancellationToken cancellationToken)
    {
        var result = store.Write(all =>
        {
            if (all.FirstOrDefault(l => l.Id == command.ListId) is not { } list)
            {
                return Result.Failure(Errors.ListNotFound(command.ListId));
            }

            return list.Items.RemoveAll(i => i.Id == command.ItemId) > 0
                ? Result.Success()
                : Result.Failure(Errors.ItemNotFound(command.ItemId));
        });
        return ValueTask.FromResult(result);
    }
}

public static class RemoveItemEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapRemoveItem()
        {
            app.MapDelete("/api/lists/{id:guid}/items/{itemId:guid}", async (Guid id, Guid itemId, ICommandHandler<RemoveItemCommand> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RemoveItemCommand(id, itemId), ct)).ToHttp(Results.NoContent))
                .WithName("RemoveItem")
                .WithTags("Items")
                .WithSummary("Remove an item from a list")
                .WithDescription("Removes an item from a shopping list.")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class RemoveItemTool
{
    [McpServerTool(Name = "remove_item", Destructive = true)]
    [Description("Remove an item from a shopping list.")]
    public static async Task<string> RemoveItem(
        [Description("Id of the shopping list.")] Guid listId,
        [Description("Id of the item.")] Guid itemId,
        ICommandHandler<RemoveItemCommand> handler, CancellationToken ct)
    {
        (await handler.HandleAsync(new RemoveItemCommand(listId, itemId), ct)).ThrowIfFailed();
        return $"Item '{itemId}' removed.";
    }
}
