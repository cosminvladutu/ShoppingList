using ShoppingList.Contracts;

namespace ShoppingList.Api.Persistence;

public sealed class ShoppingItemEntity
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; set => field = value.Trim(); }

    public int Quantity { get; set; } = 1;

    public bool IsBought { get; set; }

    public ShoppingItemDto ToDto() => new(Id, Name, Quantity, IsBought);
}

public sealed class ShoppingListEntity
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; set => field = value.Trim(); }

    public List<ShoppingItemEntity> Items { get; } = [];

    public ShoppingListDto ToDto() => new(Id, Name, [.. Items.Select(i => i.ToDto())]);

    public ShoppingListSummaryDto ToSummaryDto() => new(Id, Name, Items.Count, Items.Count(i => i.IsBought));
}
