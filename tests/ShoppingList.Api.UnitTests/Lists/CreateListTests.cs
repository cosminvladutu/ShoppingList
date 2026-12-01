using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Lists.CreateList;
using ShoppingList.Api.Features.Lists.GetLists;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Lists;
public sealed class CreateListTests
{
    [Fact]
    public async Task When_CreatingListWithValidName_Expect_CreatedList()
    {
        var store = new InMemoryShoppingListStore();
        var result = await new CreateListHandler(store).HandleAsync(new CreateListCommand("  Groceries  "), CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal("Groceries", result.Value.Name);
        Assert.Empty(result.Value.Items);
    }
    [Fact]
    public async Task When_CreatingListWithEmptyName_Expect_ValidationError()
    {
        var store = new InMemoryShoppingListStore();
        var result = await new CreateListHandler(store).HandleAsync(new CreateListCommand("  "), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
        Assert.Empty((await new GetListsHandler(store).HandleAsync(new GetListsQuery(), CancellationToken.None)).Value);
    }
    [Fact]
    public async Task When_CreatingListWithTooLongName_Expect_ValidationError()
    {
        var result = await new CreateListHandler(new InMemoryShoppingListStore()).HandleAsync(new CreateListCommand(new string('x', 101)), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
}
