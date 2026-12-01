namespace ShoppingList.Api.Common;

public static class Validation
{
    public const int MaxNameLength = 100;

    public static Error? ValidateName(string? name) => name?.Trim() switch
    {
        null or "" => Error.Validation("Name must not be empty."),
        { Length: > MaxNameLength } => Error.Validation($"Name must be at most {MaxNameLength} characters."),
        _ => null
    };

    public static Error? ValidateQuantity(int quantity) =>
        quantity < 1 ? Error.Validation("Quantity must be at least 1.") : null;
}
