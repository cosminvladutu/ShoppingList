using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Items.SetItemBought;
using ShoppingList.Api.Features.Lists.GetListById;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Items;
public sealed class SetItemBoughtTests
{
    [Fact]
    public async Task When_SettingItemBought_Expect_BoughtStateUpdated()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new SetItemBoughtHandler(store).HandleAsync(new SetItemBoughtCommand(list.Id, item.Id, true), CancellationToken.None);
        var updated = (await new GetListByIdHandler(store).HandleAsync(new GetListByIdQuery(list.Id), CancellationToken.None)).Value.Items.Single();
        Assert.True(result.IsSuccess);
        Assert.True(updated.IsBought);
    }
    [Fact]
    public async Task When_SettingItemInMissingList_Expect_NotFound()
    {
        var result = await new SetItemBoughtHandler(new InMemoryShoppingListStore()).HandleAsync(new SetItemBoughtCommand(Guid.NewGuid(), Guid.NewGuid(), true), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
    [Fact]
    public async Task When_SettingMissingItem_Expect_NotFound()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new SetItemBoughtHandler(store).HandleAsync(new SetItemBoughtCommand(list.Id, Guid.NewGuid(), true), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
