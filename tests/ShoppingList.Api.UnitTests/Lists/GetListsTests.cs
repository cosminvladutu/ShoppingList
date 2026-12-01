using ShoppingList.Api.Features.Items.SetItemBought;
using ShoppingList.Api.Features.Lists.GetLists;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Lists;
public sealed class GetListsTests
{
    [Fact]
    public async Task When_GettingLists_Expect_SummaryForEachList()
    {
        var store = new InMemoryShoppingListStore();
        var first = await TestData.CreateListAsync(store, "Groceries");
        var second = await TestData.CreateListAsync(store, "Hardware");
        var item = await TestData.AddItemAsync(store, first.Id);
        await new SetItemBoughtHandler(store).HandleAsync(new SetItemBoughtCommand(first.Id, item.Id, true), CancellationToken.None);
        var result = await new GetListsHandler(store).HandleAsync(new GetListsQuery(), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Collection(result.Value,
            summary => { Assert.Equal(first.Id, summary.Id); Assert.Equal("Groceries", summary.Name); Assert.Equal(1, summary.ItemCount); Assert.Equal(1, summary.BoughtCount); },
            summary => { Assert.Equal(second.Id, summary.Id); Assert.Equal("Hardware", summary.Name); Assert.Equal(0, summary.ItemCount); Assert.Equal(0, summary.BoughtCount); });
    }
    [Fact]
    public async Task When_GettingLists_Expect_StoreUnchanged()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        await TestData.AddItemAsync(store, list.Id);
        var handler = new GetListsHandler(store);
        var before = (await handler.HandleAsync(new GetListsQuery(), CancellationToken.None)).Value;
        var after = (await handler.HandleAsync(new GetListsQuery(), CancellationToken.None)).Value;
        Assert.Equal(before, after);
    }
}
