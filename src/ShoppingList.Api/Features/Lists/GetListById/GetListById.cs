using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Lists.GetListById;

public sealed record GetListByIdQuery(Guid ListId);

public sealed class GetListByIdHandler(InMemoryShoppingListStore store) : IQueryHandler<GetListByIdQuery, ShoppingListDto>
{
    public ValueTask<Result<ShoppingListDto>> HandleAsync(GetListByIdQuery query, CancellationToken cancellationToken)
    {
        Result<ShoppingListDto> result = store.Read(all => all.FirstOrDefault(l => l.Id == query.ListId)) is { } list
            ? list.ToDto()
            : Errors.ListNotFound(query.ListId);
        return ValueTask.FromResult(result);
    }
}

public static class GetListByIdEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapGetListById()
        {
            app.MapGet("/api/lists/{id:guid}", async (Guid id, IQueryHandler<GetListByIdQuery, ShoppingListDto> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetListByIdQuery(id), ct)).ToHttp(Results.Ok))
                .WithName("GetListById")
                .WithTags("Lists")
                .WithSummary("Get a shopping list")
                .WithDescription("Returns a shopping list with all of its items.")
                .Produces<ShoppingListDto>()
                .ProducesProblem(StatusCodes.Status404NotFound);
            return app;
        }
    }
}

[McpServerToolType]
public sealed class GetListByIdTool
{
    [McpServerTool(Name = "get_list", ReadOnly = true)]
    [Description("Get a shopping list with all of its items by list id.")]
    public static async Task<ShoppingListDto> GetList(
        [Description("Id of the shopping list.")] Guid listId,
        IQueryHandler<GetListByIdQuery, ShoppingListDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetListByIdQuery(listId), ct)).GetValueOrThrow();
}
