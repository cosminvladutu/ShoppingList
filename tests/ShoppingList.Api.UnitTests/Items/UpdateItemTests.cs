using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Items.UpdateItem;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Items;
public sealed class UpdateItemTests
{
    [Fact]
    public async Task When_UpdatingExistingItem_Expect_UpdatedNameAndQuantity()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new UpdateItemHandler(store).HandleAsync(new UpdateItemCommand(list.Id, item.Id, "  Oat milk  ", 4), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal(item.Id, result.Value.Id);
        Assert.Equal("Oat milk", result.Value.Name);
        Assert.Equal(4, result.Value.Quantity);
        Assert.False(result.Value.IsBought);
    }
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task When_UpdatingItemWithEmptyName_Expect_ValidationError(string name)
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new UpdateItemHandler(store).HandleAsync(new UpdateItemCommand(list.Id, item.Id, name, 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_UpdatingItemWithTooLongName_Expect_ValidationError()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new UpdateItemHandler(store).HandleAsync(new UpdateItemCommand(list.Id, item.Id, new string('x', 101), 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task When_UpdatingItemWithInvalidQuantity_Expect_ValidationError(int quantity)
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var item = await TestData.AddItemAsync(store, list.Id);
        var result = await new UpdateItemHandler(store).HandleAsync(new UpdateItemCommand(list.Id, item.Id, "Milk", quantity), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_UpdatingItemInMissingList_Expect_NotFound()
    {
        var result = await new UpdateItemHandler(new InMemoryShoppingListStore()).HandleAsync(new UpdateItemCommand(Guid.NewGuid(), Guid.NewGuid(), "Milk", 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
    [Fact]
    public async Task When_UpdatingMissingItem_Expect_NotFound()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new UpdateItemHandler(store).HandleAsync(new UpdateItemCommand(list.Id, Guid.NewGuid(), "Milk", 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
