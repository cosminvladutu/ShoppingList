using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Items.AddItem;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Items;
public sealed class AddItemTests
{
    [Fact]
    public async Task When_AddingItemWithValidValues_Expect_ItemAdded()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new AddItemHandler(store).HandleAsync(new AddItemCommand(list.Id, "  Milk  ", 2), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal("Milk", result.Value.Name);
        Assert.Equal(2, result.Value.Quantity);
        Assert.False(result.Value.IsBought);
    }
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task When_AddingItemWithEmptyName_Expect_ValidationError(string name)
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new AddItemHandler(store).HandleAsync(new AddItemCommand(list.Id, name, 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_AddingItemWithTooLongName_Expect_ValidationError()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new AddItemHandler(store).HandleAsync(new AddItemCommand(list.Id, new string('x', 101), 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task When_AddingItemWithInvalidQuantity_Expect_ValidationError(int quantity)
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new AddItemHandler(store).HandleAsync(new AddItemCommand(list.Id, "Milk", quantity), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_AddingItemToMissingList_Expect_NotFound()
    {
        var result = await new AddItemHandler(new InMemoryShoppingListStore()).HandleAsync(new AddItemCommand(Guid.NewGuid(), "Milk", 1), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
