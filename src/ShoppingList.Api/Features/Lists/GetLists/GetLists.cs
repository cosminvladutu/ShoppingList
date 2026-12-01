using System.ComponentModel;
using ModelContextProtocol.Server;
using ShoppingList.Api.Common;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features.Lists.GetLists;

public sealed record GetListsQuery;

public sealed class GetListsHandler(InMemoryShoppingListStore store)
    : IQueryHandler<GetListsQuery, IReadOnlyList<ShoppingListSummaryDto>>
{
    public ValueTask<Result<IReadOnlyList<ShoppingListSummaryDto>>> HandleAsync(GetListsQuery query, CancellationToken cancellationToken)
    {
        List<ShoppingListSummaryDto> lists = store.Read<List<ShoppingListSummaryDto>>(all => [with(capacity: all.Count), .. all.Select(l => l.ToSummaryDto())]);
        return ValueTask.FromResult<Result<IReadOnlyList<ShoppingListSummaryDto>>>(Result<IReadOnlyList<ShoppingListSummaryDto>>.Success(lists));
    }
}

public static class GetListsEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapGetLists()
        {
            app.MapGet("/api/lists", async (IQueryHandler<GetListsQuery, IReadOnlyList<ShoppingListSummaryDto>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new GetListsQuery(), ct)).ToHttp(Results.Ok))
                .WithName("GetLists")
                .WithTags("Lists")
                .WithSummary("Get all shopping lists")
                .WithDescription("Returns a summary (name, item count, bought count) of every shopping list.")
                .Produces<IReadOnlyList<ShoppingListSummaryDto>>();
            return app;
        }
    }
}

[McpServerToolType]
public sealed class GetListsTool
{
    [McpServerTool(Name = "get_lists", ReadOnly = true)]
    [Description("Get a summary of all shopping lists (id, name, item count, bought count).")]
    public static async Task<IReadOnlyList<ShoppingListSummaryDto>> GetLists(
        IQueryHandler<GetListsQuery, IReadOnlyList<ShoppingListSummaryDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetListsQuery(), ct)).GetValueOrThrow();
}
