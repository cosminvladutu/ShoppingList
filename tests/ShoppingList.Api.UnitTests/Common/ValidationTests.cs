using ShoppingList.Api.Common;
using Xunit;
namespace ShoppingList.Api.UnitTests.Common;
public sealed class ValidationTests
{
    [Fact]
    public void When_ValidatingNullOrWhitespaceName_Expect_ValidationError()
    {
        Assert.Equal(ErrorKind.Validation, Validation.ValidateName(null)!.Kind);
        Assert.Equal(ErrorKind.Validation, Validation.ValidateName("  ")!.Kind);
    }
    [Fact]
    public void When_ValidatingNameAtMaximumLength_Expect_NoError() => Assert.Null(Validation.ValidateName(new string('x', Validation.MaxNameLength)));
    [Fact]
    public void When_ValidatingNameOverMaximumLength_Expect_ValidationError()
    {
        var error = Validation.ValidateName(new string('x', Validation.MaxNameLength + 1));
        Assert.Equal(ErrorKind.Validation, error!.Kind);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void When_ValidatingQuantityBelowOne_Expect_ValidationError(int quantity) => Assert.Equal(ErrorKind.Validation, Validation.ValidateQuantity(quantity)!.Kind);
    [Fact]
    public void When_ValidatingQuantityAtLeastOne_Expect_NoError() => Assert.Null(Validation.ValidateQuantity(1));
}
