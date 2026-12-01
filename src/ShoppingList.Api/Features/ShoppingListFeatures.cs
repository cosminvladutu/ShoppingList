using ShoppingList.Api.Common;
using ModelContextProtocol.Server;
using ShoppingList.Api.Features.Items.AddItem;
using ShoppingList.Api.Features.Items.RemoveItem;
using ShoppingList.Api.Features.Items.SetItemBought;
using ShoppingList.Api.Features.Items.UpdateItem;
using ShoppingList.Api.Features.Lists.CreateList;
using ShoppingList.Api.Features.Lists.DeleteList;
using ShoppingList.Api.Features.Lists.GetListById;
using ShoppingList.Api.Features.Lists.GetLists;
using ShoppingList.Api.Features.Lists.RenameList;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;

namespace ShoppingList.Api.Features;

public static class ShoppingListFeatures
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddShoppingListFeatures() => services
            .AddSingleton<InMemoryShoppingListStore>()
            .AddSingleton<IQueryHandler<GetListsQuery, IReadOnlyList<ShoppingListSummaryDto>>, GetListsHandler>()
            .AddSingleton<IQueryHandler<GetListByIdQuery, ShoppingListDto>, GetListByIdHandler>()
            .AddSingleton<ICommandHandler<CreateListCommand, ShoppingListDto>, CreateListHandler>()
            .AddSingleton<ICommandHandler<RenameListCommand>, RenameListHandler>()
            .AddSingleton<ICommandHandler<DeleteListCommand>, DeleteListHandler>()
            .AddSingleton<ICommandHandler<AddItemCommand, ShoppingItemDto>, AddItemHandler>()
            .AddSingleton<ICommandHandler<UpdateItemCommand, ShoppingItemDto>, UpdateItemHandler>()
            .AddSingleton<ICommandHandler<SetItemBoughtCommand>, SetItemBoughtHandler>()
            .AddSingleton<ICommandHandler<RemoveItemCommand>, RemoveItemHandler>();

    }

    extension(IMcpServerBuilder builder)
    {
        public IMcpServerBuilder WithShoppingListTools() => builder
            .WithTools<GetListsTool>()
            .WithTools<GetListByIdTool>()
            .WithTools<CreateListTool>()
            .WithTools<RenameListTool>()
            .WithTools<DeleteListTool>()
            .WithTools<AddItemTool>()
            .WithTools<UpdateItemTool>()
            .WithTools<SetItemBoughtTool>()
            .WithTools<RemoveItemTool>();
    }

    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapShoppingListApi() => app
            .MapGetLists()
            .MapGetListById()
            .MapCreateList()
            .MapRenameList()
            .MapDeleteList()
            .MapAddItem()
            .MapUpdateItem()
            .MapSetItemBought()
            .MapRemoveItem();
    }
}
