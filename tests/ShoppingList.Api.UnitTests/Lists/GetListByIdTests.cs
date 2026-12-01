using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Lists.GetListById;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Lists;
public sealed class GetListByIdTests
{
    [Fact]
    public async Task When_GettingExistingList_Expect_ListWithItems()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id, "Apples", 3);
        var result = await new GetListByIdHandler(store).HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal(list.Id, result.Value.Id);
        Assert.Equal("Groceries", result.Value.Name);
        Assert.Equal(item, Assert.Single(result.Value.Items));
    }
    [Fact]
    public async Task When_GettingMissingList_Expect_NotFound()
    {
        var result = await new GetListByIdHandler(new InMemoryShoppingListStore()).HandleAsync(new GetListByIdQuery(Guid.NewGuid()), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
    [Fact]
    public async Task When_GettingList_Expect_StoreUnchanged()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        await TestData.AddItemAsync(store, list.Id);
        var handler = new GetListByIdHandler(store);
        var before = (await handler.HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None)).Value;
        var after = (await handler.HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None)).Value;
        Assert.Equal(before.Id, after.Id);
        Assert.Equal(before.Name, after.Name);
        Assert.Equal(before.Items, after.Items);
    }
}



