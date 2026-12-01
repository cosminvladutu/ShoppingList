using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Lists.DeleteList;
using ShoppingList.Api.Features.Lists.GetListById;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Lists;
public sealed class DeleteListTests
{
    [Fact]
    public async Task When_DeletingExistingList_Expect_ListAndItemsRemoved()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        await TestData.AddItemAsync(store, list.Id);
        var result = await new DeleteListHandler(store).HandleAsync(new DeleteListCommand(list.Id), CancellationToken.None);
        var lookup = await new GetListByIdHandler(store).HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.False(lookup.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, lookup.Error.Kind);
    }
    [Fact]
    public async Task When_DeletingMissingList_Expect_NotFound()
    {
        var result = await new DeleteListHandler(new InMemoryShoppingListStore()).HandleAsync(new DeleteListCommand(Guid.NewGuid()), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
