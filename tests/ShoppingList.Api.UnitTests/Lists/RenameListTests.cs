using ShoppingList.Api.Common;
using ShoppingList.Api.Features.Lists.GetLists;
using ShoppingList.Api.Features.Lists.RenameList;
using ShoppingList.Api.Persistence;
using Xunit;
namespace ShoppingList.Api.UnitTests.Lists;
public sealed class RenameListTests
{
    [Fact]
    public async Task When_RenamingExistingList_Expect_UpdatedName()
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new RenameListHandler(store).HandleAsync(new RenameListCommand(list.Id, "  Pantry  "), CancellationToken.None);
        var updated = (await new GetListsHandler(store).HandleAsync(new GetListsQuery(), CancellationToken.None)).Value;
        Assert.True(result.IsSuccess);
        Assert.Equal("Pantry", Assert.Single(updated).Name);
    }
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task When_RenamingListWithEmptyName_Expect_ValidationError(string name)
    {
        var store = new InMemoryShoppingListStore();
        var list = await TestData.CreateListAsync(store);
        var result = await new RenameListHandler(store).HandleAsync(new RenameListCommand(list.Id, name), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_RenamingListWithTooLongName_Expect_ValidationError()
    {
        var result = await new RenameListHandler(new InMemoryShoppingListStore()).HandleAsync(new RenameListCommand(Guid.NewGuid(), new string('x', 101)), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
    }
    [Fact]
    public async Task When_RenamingMissingList_Expect_NotFound()
    {
        var result = await new RenameListHandler(new InMemoryShoppingListStore()).HandleAsync(new RenameListCommand(Guid.NewGuid(), "Pantry"), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }
}
