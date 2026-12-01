using ShoppingList.Api.Common;
using Xunit;
namespace ShoppingList.Api.UnitTests.Common;
public sealed class ValidationTests
{
    [Fact]
    public void When_ValidatingNullOrWhitespaceName_Expect_ValidationError()
    {
        Assert.IsType<ValidationError>(Validation.ValidateName(null));
        Assert.IsType<ValidationError>(Validation.ValidateName("  "));
    }
    [Fact]
    public void When_ValidatingNameAtMaximumLength_Expect_NoError() => Assert.Null(Validation.ValidateName(new string('x', Validation.MaxNameLength)));
    [Fact]
    public void When_ValidatingNameOverMaximumLength_Expect_ValidationError()
    {
        var error = Validation.ValidateName(new string('x', Validation.MaxNameLength + 1));
        Assert.IsType<ValidationError>(error);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void When_ValidatingQuantityBelowOne_Expect_ValidationError(int quantity) => Assert.IsType<ValidationError>(Validation.ValidateQuantity(quantity));
    [Fact]
    public void When_ValidatingQuantityAtLeastOne_Expect_NoError() => Assert.Null(Validation.ValidateQuantity(1));
}
