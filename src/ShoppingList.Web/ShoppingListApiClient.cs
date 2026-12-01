using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShoppingList.Contracts;

namespace ShoppingList.Web;

public sealed class ApiException(string message, HttpStatusCode? statusCode = null, Exception? inner = null)
    : Exception(message, inner)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}

public sealed class ShoppingListApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<ShoppingListSummaryDto>> GetListsAsync(CancellationToken ct = default) =>
        await SendAsync<List<ShoppingListSummaryDto>>(HttpMethod.Get, "api/lists", null, ct) ?? [];

    public Task<ShoppingListDto?> GetListAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<ShoppingListDto>(HttpMethod.Get, $"api/lists/{id}", null, ct);

    public Task<ShoppingListDto?> CreateListAsync(string name, CancellationToken ct = default) =>
        SendAsync<ShoppingListDto>(HttpMethod.Post, "api/lists", new CreateShoppingListRequest(name), ct);

    public Task<ShoppingListDto?> RenameListAsync(Guid id, string name, CancellationToken ct = default) =>
        SendAsync<ShoppingListDto>(HttpMethod.Put, $"api/lists/{id}", new RenameShoppingListRequest(name), ct);

    public Task DeleteListAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Delete, $"api/lists/{id}", null, ct);

    public Task<ShoppingItemDto?> AddItemAsync(Guid listId, string name, int quantity, CancellationToken ct = default) =>
        SendAsync<ShoppingItemDto>(HttpMethod.Post, $"api/lists/{listId}/items", new AddItemRequest(name, quantity), ct);

    public Task<ShoppingItemDto?> UpdateItemAsync(Guid listId, Guid itemId, string name, int quantity, CancellationToken ct = default) =>
        SendAsync<ShoppingItemDto>(HttpMethod.Put, $"api/lists/{listId}/items/{itemId}", new UpdateItemRequest(name, quantity), ct);

    public Task<ShoppingItemDto?> SetBoughtAsync(Guid listId, Guid itemId, bool isBought, CancellationToken ct = default) =>
        SendAsync<ShoppingItemDto>(HttpMethod.Put, $"api/lists/{listId}/items/{itemId}/bought", new { isBought }, ct);

    public Task DeleteItemAsync(Guid listId, Guid itemId, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Delete, $"api/lists/{listId}/items/{itemId}", null, ct);

    private async Task<T?> SendAsync<T>(HttpMethod method, string uri, object? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, uri);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new ApiException(await ReadErrorAsync(response, ct), response.StatusCode);
            }

            if (method == HttpMethod.Delete || response.StatusCode == HttpStatusCode.NoContent)
            {
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(ct);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException("The API is unreachable. Please try again.", null, ex);
        }
        catch (JsonException ex)
        {
            throw new ApiException("The API returned an unexpected response.", null, ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new ApiException("The API request timed out.", null, ex);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var fallback = response.StatusCode == HttpStatusCode.NotFound
            ? "Not found."
            : $"Request failed ({(int)response.StatusCode} {response.ReasonPhrase}).";

        try
        {
            var json = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            if (json.ValueKind != JsonValueKind.Object)
            {
                return fallback;
            }

            if (json.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(p => p.Value.ValueKind == JsonValueKind.Array ? p.Value.EnumerateArray() : [])
                    .Select(e => e.GetString())
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                {
                    return joined;
                }
            }

            foreach (var key in new[] { "detail", "title" })
            {
                if (json.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s)
                {
                    return s;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
        }

        return fallback;
    }
}
