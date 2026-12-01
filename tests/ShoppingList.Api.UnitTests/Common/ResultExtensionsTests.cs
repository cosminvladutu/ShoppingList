using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ShoppingList.Api.Common;
using Xunit;

namespace ShoppingList.Api.UnitTests.Common;

public sealed class ResultExtensionsTests
{
    [Fact]
    public async Task When_ConvertingSuccessfulResultToHttp_Expect_SuccessResponse()
    {
        var response = Result.Success().ToHttp(() => Results.NoContent());
        using var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
    }

    [Fact]
    public async Task When_ConvertingValidationFailureToHttp_Expect_BadRequest()
    {
        var response = Error.Validation("invalid").ToProblem();
        using var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task When_ConvertingNotFoundFailureToHttp_Expect_NotFound()
    {
        var response = Error.NotFound("missing").ToProblem();
        using var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public void When_GettingValueOrThrowFromFailedResult_Expect_McpException()
    {
        var result = Result<int>.Failure(Error.Validation("invalid"));

        var exception = Assert.Throws<McpException>(() => result.GetValueOrThrow());

        Assert.Equal("invalid", exception.Message);
    }

    [Fact]
    public void When_ThrowingForFailedResult_Expect_McpException()
    {
        Result result = Result.Failure(Error.NotFound("missing"));

        var exception = Assert.Throws<McpException>(() => result.ThrowIfFailed());

        Assert.Equal("missing", exception.Message);
    }
}

