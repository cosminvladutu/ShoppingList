using ShoppingList.Api.Common;
using Xunit;
namespace ShoppingList.Api.UnitTests.Common;
public sealed class ResultTests
{
    [Fact]
    public void When_CreatingSuccessfulResult_Expect_ValueAvailable()
    {
        var result = Result<int>.Success(42);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Throws<InvalidOperationException>(() => _ = result.Error);
    }
    [Fact]
    public void When_CreatingFailedResult_Expect_ErrorAvailable()
    {
        var error = Error.Validation("invalid");
        var result = Result<int>.Failure(error);
        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }
    [Fact]
    public void When_CreatingNonGenericSuccessfulResult_Expect_SuccessWithoutError()
    {
        var result = Result.Success();
        Assert.True(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => _ = result.Error);
    }
    [Fact]
    public void When_CreatingNonGenericFailedResult_Expect_ErrorAvailable()
    {
        var error = Error.NotFound("missing");
        Result result = error;
        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
    }
}
