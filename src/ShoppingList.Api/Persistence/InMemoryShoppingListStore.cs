namespace ShoppingList.Api.Persistence;

public sealed class InMemoryShoppingListStore
{
    private readonly Lock _gate = new();
    private readonly List<ShoppingListEntity> _lists = [];

    public TResult Read<TResult>(Func<IReadOnlyList<ShoppingListEntity>, TResult> query)
    {
        lock (_gate)
        {
            return query(_lists);
        }
    }

    public TResult Write<TResult>(Func<List<ShoppingListEntity>, TResult> command)
    {
        lock (_gate)
        {
            return command(_lists);
        }
    }
}
