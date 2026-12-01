namespace ShoppingList.Api.Common;

// C# 15 closed hierarchy: the compiler knows every possible error, so switches need no default arm.
public closed record Error(string Message)
{
    public static Error NotFound(string message) => new NotFoundError(message);

    public static Error Validation(string message) => new ValidationError(message);
}

public sealed record NotFoundError(string Message) : Error(Message);

public sealed record ValidationError(string Message) : Error(Message);

public readonly record struct Unit;

// C# 15 union types: a result is either a value or an error, and converts implicitly from both.
public union Result(Unit, Error)
{
    public bool IsSuccess => Value is Unit;

    public Error Error => Value as Error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new Unit();

    public static Result Failure(Error error) => error;
}

public union Result<T>(T, Error)
{
    public bool IsSuccess => Value is T;

    public T Data => Value is T data ? data : throw new InvalidOperationException("A failed result has no value.");

    public Error Error => Value as Error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result<T> Success(T data) => data;

    public static Result<T> Failure(Error error) => error;
}
