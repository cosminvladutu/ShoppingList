namespace ShoppingList.Api.Common;

public static class Errors
{
    public static Error ListNotFound(Guid listId) => Error.NotFound($"Shopping list '{listId}' was not found.");

    public static Error ItemNotFound(Guid itemId) => Error.NotFound($"Item '{itemId}' was not found.");
}
