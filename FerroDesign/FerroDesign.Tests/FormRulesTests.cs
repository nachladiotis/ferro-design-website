using FerroDesign.Web.Backoffice;

namespace FerroDesign.Tests;

public class FormRulesTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("210", 210)]
    [InlineData(" 1.200 € ", 1200)]
    [InlineData("1200", 1200)]
    [InlineData("12.500", 12500)]
    public void Price_is_read_as_whole_euros(string? typed, int? euros)
    {
        Assert.True(FormRules.TryReadPrice(typed, out var price));
        Assert.Equal(euros, price);
    }

    [Theory]
    [InlineData("12,50")]
    [InlineData("12.5")]
    [InlineData("-5")]
    [InlineData("δέκα")]
    [InlineData("12345678")]
    public void Anything_else_is_not_a_price(string typed) => Assert.False(FormRules.TryReadPrice(typed, out _));
}
