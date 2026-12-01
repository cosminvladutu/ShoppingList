using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;

namespace ShoppingList.Api.Features.Items.SetItemBought;

public sealed record SetBoughtRequest(bool IsBought);

public sealed record SetItemBoughtCommand(Guid ListId, Guid ItemId, bool IsBought);

public sealed class SetItemBoughtHandler(InMemoryShoppingListStore store) : ICommandHandler<SetItemBoughtCommand>
{
    public ValueTask<Result> HandleAsync(SetItemBoughtCommand command, CancellationToken cancellationToken)
    {
        var result = store.Write(all =>
        {
            if (all.FirstOrDefault(l => l.Id == command.ListId) is not { } list)
            {
                return Result.Failure(Errors.ListNotFound(command.ListId));
            }

            if (list.Items.FirstOrDefault(i => i.Id == command.ItemId) is not { } item)
            {
                return Result.Failure(Errors.ItemNotFound(command.ItemId));
            }

            item.IsBought = command.IsBought;
            return Result.Success();
        });
        return ValueTask.FromResult(result);
    }
}

public static class SetItemBoughtEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapSetItemBought()
        {
            app.MapPut("/api/lists/{id:guid}/items/{itemId:guid}/bought", async (Guid id, Guid itemId, SetBoughtRequest request, ICommandHandler<SetItemBoughtCommand> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new SetItemBoughtCommand(id, itemId, request.IsBought), ct)).ToHttp(Results.NoContent))
                .WithName("SetItemBought")
                .WithTags("Items")
                .WithSummary("Mark an item as bought or not bought")
                .WithDescription("Sets the bought flag of an item.")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class SetItemBoughtTool
{
    [McpServerTool(Name = "set_item_bought", Idempotent = true)]
    [Description("Mark an item as bought or not bought.")]
    public static async Task<string> SetItemBought(
        [Description("Id of the shopping list.")] Guid listId,
        [Description("Id of the item.")] Guid itemId,
        [Description("True when the item has been bought.")] bool isBought,
        ICommandHandler<SetItemBoughtCommand> handler, CancellationToken ct)
    {
        (await handler.HandleAsync(new SetItemBoughtCommand(listId, itemId, isBought), ct)).ThrowIfFailed();
        return $"Item '{itemId}' marked as {(isBought ? "bought" : "not bought")}.";
    }
}
