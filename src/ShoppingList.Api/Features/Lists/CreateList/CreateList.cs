using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Lists.CreateList;

public sealed record CreateListCommand(string Name);

public sealed class CreateListHandler(InMemoryShoppingListStore store) : ICommandHandler<CreateListCommand, ShoppingListDto>
{
    public ValueTask<Result<ShoppingListDto>> HandleAsync(CreateListCommand command, CancellationToken cancellationToken)
    {
        if (Validation.ValidateName(command.Name) is { } error)
        {
            return ValueTask.FromResult<Result<ShoppingListDto>>(error);
        }

        var list = new ShoppingListEntity { Name = command.Name };
        store.Write(all =>
        {
            all.Add(list);
            return list;
        });
        return ValueTask.FromResult<Result<ShoppingListDto>>(list.ToDto());
    }
}

public static class CreateListEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapCreateList()
        {
            app.MapPost("/api/lists", async (CreateShoppingListRequest request, ICommandHandler<CreateListCommand, ShoppingListDto> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new CreateListCommand(request.Name), ct))
                        .ToHttp(list => Results.CreatedAtRoute("GetListById", new { id = list.Id }, list)))
                .WithName("CreateList")
                .WithTags("Lists")
                .WithSummary("Create a shopping list")
                .WithDescription("Creates an empty shopping list. The name is required and at most 100 characters.")
                .Produces<ShoppingListDto>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class CreateListTool
{
    [McpServerTool(Name = "create_list")]
    [Description("Create a new, empty shopping list and return it.")]
    public static async Task<ShoppingListDto> CreateList(
        [Description("Name of the list (1-100 characters).")] string name,
        ICommandHandler<CreateListCommand, ShoppingListDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new CreateListCommand(name), ct)).GetValueOrThrow();
}
