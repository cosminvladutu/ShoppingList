namespace ShoppingList.Contracts;

public sealed record ShoppingListSummaryDto(Guid Id, string Name, int ItemCount, int BoughtCount);

public sealed record ShoppingListDto(Guid Id, string Name, IReadOnlyList<ShoppingItemDto> Items);

public sealed record ShoppingItemDto(Guid Id, string Name, int Quantity, bool IsBought);

public sealed record CreateShoppingListRequest(string Name);

public sealed record RenameShoppingListRequest(string Name);

public sealed record AddItemRequest(string Name, int Quantity = 1);

public sealed record UpdateItemRequest(string Name, int Quantity);
