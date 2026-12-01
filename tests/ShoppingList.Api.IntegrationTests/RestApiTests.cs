using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ShoppingList.Contracts;

namespace ShoppingList.Api.IntegrationTests;

public sealed class RestApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RestApiTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    private async Task<ShoppingListDto> CreateListAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest(name), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ShoppingListDto>(TestContext.Current.CancellationToken))!;
    }

    private async Task<ShoppingItemDto> AddItemAsync(Guid listId, string name, int quantity)
    {
        var response = await _client.PostAsJsonAsync($"/api/lists/{listId}/items", new AddItemRequest(name, quantity), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ShoppingItemDto>(TestContext.Current.CancellationToken))!;
    }

    private Task<ShoppingListDto?> GetListAsync(Guid id) =>
        _client.GetFromJsonAsync<ShoppingListDto>($"/api/lists/{id}", TestContext.Current.CancellationToken);

    [Fact]
    public async Task When_CreatingList_Expect_CreatedWithLocationHeader()
    {
        var response = await _client.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest("Groceries"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<ShoppingListDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(list);
        Assert.Equal("Groceries", list.Name);
        Assert.Empty(list.Items);
        Assert.EndsWith($"/api/lists/{list.Id}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task When_FollowingCreateLocationHeader_Expect_ListReturned()
    {
        var response = await _client.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest("Hardware"), TestContext.Current.CancellationToken);

        var fetched = await _client.GetAsync(response.Headers.Location, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var list = await fetched.Content.ReadFromJsonAsync<ShoppingListDto>(TestContext.Current.CancellationToken);
        Assert.Equal("Hardware", list!.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task When_CreatingListWithBlankName_Expect_BadRequest(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest(name), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task When_CreatingListWithTooLongName_Expect_BadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest(new string('x', 101)), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task When_GettingUnknownList_Expect_NotFound()
    {
        var response = await _client.GetAsync($"/api/lists/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_ListingLists_Expect_SummariesWithCounts()
    {
        var list = await CreateListAsync("Summary list");
        var item1 = await AddItemAsync(list.Id, "Milk", 2);
        await AddItemAsync(list.Id, "Bread", 1);
        var bought = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{item1.Id}/bought", new { isBought = true }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, bought.StatusCode);

        var summaries = await _client.GetFromJsonAsync<List<ShoppingListSummaryDto>>("/api/lists", TestContext.Current.CancellationToken);

        var summary = Assert.Single(summaries!, s => s.Id == list.Id);
        Assert.Equal("Summary list", summary.Name);
        Assert.Equal(2, summary.ItemCount);
        Assert.Equal(1, summary.BoughtCount);
    }

    [Fact]
    public async Task When_RenamingList_Expect_NoContentAndNewName()
    {
        var list = await CreateListAsync("Old");

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}", new RenameShoppingListRequest("New"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("New", (await GetListAsync(list.Id))!.Name);
    }

    [Fact]
    public async Task When_RenamingListWithBlankName_Expect_BadRequest()
    {
        var list = await CreateListAsync("Keep");

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}", new RenameShoppingListRequest(" "), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Keep", (await GetListAsync(list.Id))!.Name);
    }

    [Fact]
    public async Task When_RenamingUnknownList_Expect_NotFound()
    {
        var response = await _client.PutAsJsonAsync($"/api/lists/{Guid.NewGuid()}", new RenameShoppingListRequest("X"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_DeletingList_Expect_NoContentThenNotFound()
    {
        var list = await CreateListAsync("Temp");

        var response = await _client.DeleteAsync($"/api/lists/{list.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await _client.GetAsync($"/api/lists/{list.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task When_DeletingUnknownList_Expect_NotFound()
    {
        var response = await _client.DeleteAsync($"/api/lists/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_AddingItem_Expect_CreatedAndItemInList()
    {
        var list = await CreateListAsync("Items");

        var response = await _client.PostAsJsonAsync($"/api/lists/{list.Id}/items", new AddItemRequest("Eggs", 12), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var item = await response.Content.ReadFromJsonAsync<ShoppingItemDto>(TestContext.Current.CancellationToken);
        Assert.Equal("Eggs", item!.Name);
        Assert.Equal(12, item.Quantity);
        Assert.False(item.IsBought);
        var fetched = await GetListAsync(list.Id);
        Assert.Contains(fetched!.Items, i => i.Id == item.Id);
    }

    [Fact]
    public async Task When_AddingItemWithoutQuantity_Expect_DefaultQuantityOne()
    {
        var list = await CreateListAsync("Defaults");

        var response = await _client.PostAsJsonAsync($"/api/lists/{list.Id}/items", new { name = "Salt" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<ShoppingItemDto>(TestContext.Current.CancellationToken);
        Assert.Equal(1, item!.Quantity);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("Milk", 0)]
    [InlineData("Milk", -3)]
    public async Task When_AddingInvalidItem_Expect_BadRequest(string name, int quantity)
    {
        var list = await CreateListAsync("Invalid");

        var response = await _client.PostAsJsonAsync($"/api/lists/{list.Id}/items", new AddItemRequest(name, quantity), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await GetListAsync(list.Id))!.Items);
    }

    [Fact]
    public async Task When_AddingItemToUnknownList_Expect_NotFound()
    {
        var response = await _client.PostAsJsonAsync($"/api/lists/{Guid.NewGuid()}/items", new AddItemRequest("Milk", 1), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_UpdatingItem_Expect_OkWithUpdatedValues()
    {
        var list = await CreateListAsync("Update");
        var item = await AddItemAsync(list.Id, "Milk", 1);

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{item.Id}", new UpdateItemRequest("Oat milk", 4), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ShoppingItemDto>(TestContext.Current.CancellationToken);
        Assert.Equal(item.Id, updated!.Id);
        Assert.Equal("Oat milk", updated.Name);
        Assert.Equal(4, updated.Quantity);
        var stored = Assert.Single((await GetListAsync(list.Id))!.Items);
        Assert.Equal("Oat milk", stored.Name);
        Assert.Equal(4, stored.Quantity);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("Milk", 0)]
    public async Task When_UpdatingItemWithInvalidData_Expect_BadRequest(string name, int quantity)
    {
        var list = await CreateListAsync("UpdateInvalid");
        var item = await AddItemAsync(list.Id, "Milk", 1);

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{item.Id}", new UpdateItemRequest(name, quantity), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task When_UpdatingUnknownItem_Expect_NotFound()
    {
        var list = await CreateListAsync("UpdateMissing");

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{Guid.NewGuid()}", new UpdateItemRequest("A", 1), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_SettingItemBought_Expect_NoContentAndFlagToggles()
    {
        var list = await CreateListAsync("Bought");
        var item = await AddItemAsync(list.Id, "Milk", 1);

        var on = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{item.Id}/bought", new { isBought = true }, TestContext.Current.CancellationToken);
        var afterOn = Assert.Single((await GetListAsync(list.Id))!.Items).IsBought;
        var off = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{item.Id}/bought", new { isBought = false }, TestContext.Current.CancellationToken);
        var afterOff = Assert.Single((await GetListAsync(list.Id))!.Items).IsBought;

        Assert.Equal(HttpStatusCode.NoContent, on.StatusCode);
        Assert.True(afterOn);
        Assert.Equal(HttpStatusCode.NoContent, off.StatusCode);
        Assert.False(afterOff);
    }

    [Fact]
    public async Task When_SettingBoughtOnUnknownItem_Expect_NotFound()
    {
        var list = await CreateListAsync("BoughtMissing");

        var response = await _client.PutAsJsonAsync($"/api/lists/{list.Id}/items/{Guid.NewGuid()}/bought", new { isBought = true }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_RemovingItem_Expect_NoContentAndItemGone()
    {
        var list = await CreateListAsync("Remove");
        var item = await AddItemAsync(list.Id, "Milk", 1);

        var response = await _client.DeleteAsync($"/api/lists/{list.Id}/items/{item.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await GetListAsync(list.Id))!.Items);
    }

    [Fact]
    public async Task When_RemovingUnknownItem_Expect_NotFound()
    {
        var list = await CreateListAsync("RemoveMissing");

        var response = await _client.DeleteAsync($"/api/lists/{list.Id}/items/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_RemovingItemFromUnknownList_Expect_NotFound()
    {
        var response = await _client.DeleteAsync($"/api/lists/{Guid.NewGuid()}/items/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_ListIdIsNotAGuid_Expect_NotFound()
    {
        var response = await _client.GetAsync("/api/lists/not-a-guid", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
