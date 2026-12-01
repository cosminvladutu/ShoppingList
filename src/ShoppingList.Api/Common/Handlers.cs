namespace ShoppingList.Api.Common;

public interface ICommandHandler<in TCommand, TResult>
{
    ValueTask<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface ICommandHandler<in TCommand>
{
    ValueTask<Result> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
{
    ValueTask<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
