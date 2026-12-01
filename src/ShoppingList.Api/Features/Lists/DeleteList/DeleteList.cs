using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;

namespace ShoppingList.Api.Features.Lists.DeleteList;

public sealed record DeleteListCommand(Guid ListId);

public sealed class DeleteListHandler(InMemoryShoppingListStore store) : ICommandHandler<DeleteListCommand>
{
    public ValueTask<Result> HandleAsync(DeleteListCommand command, CancellationToken cancellationToken)
    {
        var result = store.Write(all => all.RemoveAll(l => l.Id == command.ListId) > 0
            ? Result.Success()
            : Result.Failure(Errors.ListNotFound(command.ListId)));
        return ValueTask.FromResult(result);
    }
}

public static class DeleteListEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapDeleteList()
        {
            app.MapDelete("/api/lists/{id:guid}", async (Guid id, ICommandHandler<DeleteListCommand> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new DeleteListCommand(id), ct)).ToHttp(Results.NoContent))
                .WithName("DeleteList")
                .WithTags("Lists")
                .WithSummary("Delete a shopping list")
                .WithDescription("Deletes a shopping list together with all of its items.")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class DeleteListTool
{
    [McpServerTool(Name = "delete_list", Destructive = true)]
    [Description("Delete a shopping list and all of its items.")]
    public static async Task<string> DeleteList(
        [Description("Id of the shopping list.")] Guid listId,
        ICommandHandler<DeleteListCommand> handler, CancellationToken ct)
    {
        (await handler.HandleAsync(new DeleteListCommand(listId), ct)).ThrowIfFailed();
        return $"List '{listId}' deleted.";
    }
}
