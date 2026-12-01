using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Items.RemoveItem;
using ShoppingList.Api.Features.Lists.GetListById;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Items;
public sealed class RemoveItemTests
{
    [Fact]
    public async Task When_RemovingExistingItem_Expect_ItemRemoved()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new RemoveItemHandler(store).HandleAsync(new RemoveItemCommand(list.Id, item.Id), CancellationToken.None);
        var remaining = (await new GetListByIdHandler(store).HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None)).Value.Items;
        Assert.True(result.IsSuccess);
        Assert.Empty(remaining);
    }
    [Fact]
    public async Task When_RemovingItemFromMissingList_Expect_NotFound()
    {
        var result = await new RemoveItemHandler(new InMemoryShoppingListStore()).HandleAsync(new RemoveItemCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
    [Fact]
    public async Task When_RemovingMissingItem_Expect_NotFound()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new RemoveItemHandler(store).HandleAsync(new RemoveItemCommand(list.Id, Guid.NewGuid()), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
