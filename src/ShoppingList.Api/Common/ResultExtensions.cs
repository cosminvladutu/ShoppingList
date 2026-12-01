using ModelContextProtocol;

namespace ShoppingList.Api.Common;

public static class ResultExtensions
{
    extension(Error error)
    {
        public IResult ToProblem() => error.Kind switch
        {
            ErrorKind.NotFound => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status404NotFound, title: "Not Found"),
            _ => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status400BadRequest, title: "Validation failed")
        };
    }

    extension(Result result)
    {
        public IResult ToHttp(Func<IResult> onSuccess) => result.IsSuccess ? onSuccess() : result.Error.ToProblem();

        public void ThrowIfFailed()
        {
            if (!result.IsSuccess)
            {
                throw new McpException(result.Error.Message);
            }
        }
    }

    extension<T>(Result<T> result)
    {
        public IResult ToHttp(Func<T, IResult> onSuccess) => result.IsSuccess ? onSuccess(result.Value) : result.Error.ToProblem();

        public T GetValueOrThrow() =>
            result.IsSuccess ? result.Value : throw new McpException(result.Error.Message);
    }
}
