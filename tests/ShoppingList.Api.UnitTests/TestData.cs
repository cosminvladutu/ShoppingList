using ShoppingList.Api.Features.Items.AddItem;
using ShoppingList.Api.Features.Lists.CreateList;
using ShoppingList.Api.Persistence;
using ShoppingList.Contracts;
using Xunit;
namespace ShoppingList.Api.UnitTests;
internal static class TestData
{
    public static async Task<ShoppingListDto> CreateListAsync(InMemoryShoppingListStore store, string name = "Groceries")
    {
        var result = await new CreateListHandler(store).HandleAsync(new CreateListCommand(name), CancellationToken.None);
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Message);
        return result.Value;
    }
    public static async Task<ShoppingItemDto> AddItemAsync(InMemoryShoppingListStore store, Guid listId, string name = "Milk", int quantity = 1)
    {
        var result = await new AddItemHandler(store).HandleAsync(new AddItemCommand(listId, name, quantity), CancellationToken.None);
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Message);
        return result.Value;
    }
}
