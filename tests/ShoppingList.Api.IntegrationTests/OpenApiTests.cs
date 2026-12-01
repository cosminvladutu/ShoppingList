using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShoppingList.Api.IntegrationTests;

public sealed class OpenApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OpenApiTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task When_RequestingOpenApiDocument_Expect_OkWithTitle()
    {
        var response = await _client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Shopping List API", doc.RootElement.GetProperty("info").GetProperty("title").GetString());
    }

    [Fact]
    public async Task When_RequestingOpenApiDocument_Expect_AllRoutesAndMethodsPresent()
    {
        var response = await _client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var paths = doc.RootElement.GetProperty("paths");

        AssertOperations(paths, "/api/lists", "get", "post");
        AssertOperations(paths, "/api/lists/{id}", "get", "put", "delete");
        AssertOperations(paths, "/api/lists/{id}/items", "post");
        AssertOperations(paths, "/api/lists/{id}/items/{itemId}", "put", "delete");
        AssertOperations(paths, "/api/lists/{id}/items/{itemId}/bought", "put");
    }

    private static void AssertOperations(JsonElement paths, string path, params string[] methods)
    {
        Assert.True(paths.TryGetProperty(path, out var item), $"Missing path {path}");
        foreach (var method in methods)
        {
            Assert.True(item.TryGetProperty(method, out _), $"Missing {method} on {path}");
        }
    }
}
