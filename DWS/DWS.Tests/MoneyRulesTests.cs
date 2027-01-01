// Purpose: Tests currency precision validation used by payment and service-charge actions.
using DWS.Framework.Validation;
using Xunit;

namespace DWS.Tests;

public sealed class MoneyRulesTests
{
    [Theory]
    [InlineData("0.01", true)]
    [InlineData("10", true)]
    [InlineData("10.1", true)]
    [InlineData("10.10", true)]
    [InlineData("10.100", true)]
    [InlineData("10.001", false)]
    [InlineData("10.005", false)]
    [InlineData("999.999", false)]
    [InlineData("-5.00", true)]
    public void HasAtMostTwoDecimalPlaces_ReturnsExpectedResult(
        string value,
        bool expected)
    {
        var amount = decimal.Parse(
            value,
            System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, MoneyRules.HasAtMostTwoDecimalPlaces(amount));
    }
}
