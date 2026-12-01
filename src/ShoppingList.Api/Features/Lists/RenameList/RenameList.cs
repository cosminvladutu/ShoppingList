using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Lists.RenameList;

public sealed record RenameListCommand(Guid ListId, string Name);

public sealed class RenameListHandler(InMemoryShoppingListStore store) : ICommandHandler<RenameListCommand>
{
    public ValueTask<Result> HandleAsync(RenameListCommand command, CancellationToken cancellationToken)
    {
        if (Validation.ValidateName(command.Name) is { } error)
        {
            return ValueTask.FromResult<Result>(error);
        }

        var result = store.Write(all =>
        {
            if (all.FirstOrDefault(l => l.Id == command.ListId) is not { } list)
            {
                return Result.Failure(Errors.ListNotFound(command.ListId));
            }

            list.Name = command.Name;
            return Result.Success();
        });
        return ValueTask.FromResult(result);
    }
}

public static class RenameListEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapRenameList()
        {
            app.MapPut("/api/lists/{id:guid}", async (Guid id, RenameShoppingListRequest request, ICommandHandler<RenameListCommand> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new RenameListCommand(id, request.Name), ct)).ToHttp(Results.NoContent))
                .WithName("RenameList")
                .WithTags("Lists")
                .WithSummary("Rename a shopping list")
                .WithDescription("Changes the name of an existing shopping list.")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class RenameListTool
{
    [McpServerTool(Name = "rename_list", Idempotent = true)]
    [Description("Rename an existing shopping list.")]
    public static async Task<string> RenameList(
        [Description("Id of the shopping list.")] Guid listId,
        [Description("New name (1-100 characters).")] string name,
        ICommandHandler<RenameListCommand> handler, CancellationToken ct)
    {
        (await handler.HandleAsync(new RenameListCommand(listId, name), ct)).ThrowIfFailed();
        return $"List '{listId}' renamed to '{name.Trim()}'.";
    }
}
