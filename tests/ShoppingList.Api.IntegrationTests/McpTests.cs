using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ShoppingList.Contracts;

namespace ShoppingList.Api.IntegrationTests;

public sealed class McpTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly WebApplicationFactory<Program> _factory;

    public McpTests(WebApplicationFactory<Program> factory) => _factory = factory;

    private async Task<McpClient> ConnectAsync()
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(_factory.Server.BaseAddress, "/mcp") },
            _factory.CreateClient(),
            ownsHttpClient: true);
        return await McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);
    }

    private static T Deserialize<T>(CallToolResult result)
    {
        Assert.NotEqual(true, result.IsError);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    private static Dictionary<string, object?> Args(params (string Key, object? Value)[] args) =>
        args.ToDictionary(a => a.Key, a => a.Value);

    [Fact]
    public async Task When_ListingTools_Expect_AllShoppingListToolsExposed()
    {
        await using var client = await ConnectAsync();

        var tools = await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        var names = tools.Select(t => t.Name).Order().ToArray();
        string[] expected =
        [
            "add_item", "create_list", "delete_list", "get_list", "get_lists",
            "remove_item", "rename_list", "set_item_bought", "update_item"
        ];
        Assert.Equal(expected, names);
    }

    [Fact]
    public async Task When_CreatingListAndItemViaMcp_Expect_GetListReturnsThem()
    {
        await using var client = await ConnectAsync();
        var ct = TestContext.Current.CancellationToken;

        var list = Deserialize<ShoppingListDto>(await client.CallToolAsync("create_list", Args(("name", "Via MCP")), cancellationToken: ct));
        var item = Deserialize<ShoppingItemDto>(await client.CallToolAsync("add_item", Args(("listId", list.Id), ("name", "Apples"), ("quantity", 3)), cancellationToken: ct));
        var fetched = Deserialize<ShoppingListDto>(await client.CallToolAsync("get_list", Args(("listId", list.Id)), cancellationToken: ct));

        Assert.Equal("Via MCP", fetched.Name);
        var stored = Assert.Single(fetched.Items);
        Assert.Equal(item.Id, stored.Id);
        Assert.Equal("Apples", stored.Name);
        Assert.Equal(3, stored.Quantity);
    }

    [Fact]
    public async Task When_DataCreatedViaMcp_Expect_RestSeesIt()
    {
        await using var client = await ConnectAsync();
        var ct = TestContext.Current.CancellationToken;
        var list = Deserialize<ShoppingListDto>(await client.CallToolAsync("create_list", Args(("name", "Shared")), cancellationToken: ct));
        var item = Deserialize<ShoppingItemDto>(await client.CallToolAsync("add_item", Args(("listId", list.Id), ("name", "Tea"), ("quantity", 2)), cancellationToken: ct));
        Assert.NotEqual(true, (await client.CallToolAsync("set_item_bought", Args(("listId", list.Id), ("itemId", item.Id), ("isBought", true)), cancellationToken: ct)).IsError);
        using var http = _factory.CreateClient();

        var rest = await http.GetFromJsonAsync<ShoppingListDto>($"/api/lists/{list.Id}", ct);

        Assert.Equal("Shared", rest!.Name);
        var stored = Assert.Single(rest.Items);
        Assert.Equal("Tea", stored.Name);
        Assert.Equal(2, stored.Quantity);
        Assert.True(stored.IsBought);
    }

    [Fact]
    public async Task When_DataCreatedViaRest_Expect_McpGetListsSeesIt()
    {
        var ct = TestContext.Current.CancellationToken;
        using var http = _factory.CreateClient();
        var created = await http.PostAsJsonAsync("/api/lists", new CreateShoppingListRequest("From REST"), ct);
        var list = (await created.Content.ReadFromJsonAsync<ShoppingListDto>(ct))!;
        await using var client = await ConnectAsync();

        var fetched = Deserialize<ShoppingListDto>(await client.CallToolAsync("get_list", Args(("listId", list.Id)), cancellationToken: ct));

        Assert.Equal("From REST", fetched.Name);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task When_MutatingViaMcp_Expect_RenameUpdateRemoveDeleteApplied()
    {
        await using var client = await ConnectAsync();
        var ct = TestContext.Current.CancellationToken;
        using var http = _factory.CreateClient();
        var list = Deserialize<ShoppingListDto>(await client.CallToolAsync("create_list", Args(("name", "Before")), cancellationToken: ct));
        var item = Deserialize<ShoppingItemDto>(await client.CallToolAsync("add_item", Args(("listId", list.Id), ("name", "Milk"), ("quantity", 1)), cancellationToken: ct));

        await client.CallToolAsync("rename_list", Args(("listId", list.Id), ("name", "After")), cancellationToken: ct);
        await client.CallToolAsync("update_item", Args(("listId", list.Id), ("itemId", item.Id), ("name", "Oat milk"), ("quantity", 5)), cancellationToken: ct);
        var afterUpdate = (await http.GetFromJsonAsync<ShoppingListDto>($"/api/lists/{list.Id}", ct))!;
        await client.CallToolAsync("remove_item", Args(("listId", list.Id), ("itemId", item.Id)), cancellationToken: ct);
        var afterRemove = (await http.GetFromJsonAsync<ShoppingListDto>($"/api/lists/{list.Id}", ct))!;
        await client.CallToolAsync("delete_list", Args(("listId", list.Id)), cancellationToken: ct);
        var afterDelete = await http.GetAsync($"/api/lists/{list.Id}", ct);

        Assert.Equal("After", afterUpdate.Name);
        Assert.Equal("Oat milk", Assert.Single(afterUpdate.Items).Name);
        Assert.Equal(5, afterUpdate.Items[0].Quantity);
        Assert.Empty(afterRemove.Items);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task When_GettingMissingListViaMcp_Expect_IsError()
    {
        await using var client = await ConnectAsync();

        var result = await client.CallToolAsync("get_list", Args(("listId", Guid.NewGuid())), cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
    }

    [Fact]
    public async Task When_AddingInvalidItemViaMcp_Expect_IsError()
    {
        await using var client = await ConnectAsync();
        var ct = TestContext.Current.CancellationToken;
        var list = Deserialize<ShoppingListDto>(await client.CallToolAsync("create_list", Args(("name", "Validation")), cancellationToken: ct));

        var result = await client.CallToolAsync("add_item", Args(("listId", list.Id), ("name", "Milk"), ("quantity", 0)), cancellationToken: ct);

        Assert.True(result.IsError);
    }
}
