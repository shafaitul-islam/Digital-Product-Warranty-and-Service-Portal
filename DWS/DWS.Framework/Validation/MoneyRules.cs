namespace DWS.Framework.Validation;

/// <summary>
/// Validates monetary values before they are stored in decimal(18,2) columns
/// or sent to a payment gateway.
/// </summary>
public static class MoneyRules
{
    /// <summary>
    /// Returns true when a value can be represented exactly with two decimal places.
    /// Values such as 12.340 are accepted because they are exactly 12.34.
    /// </summary>
    public static bool HasAtMostTwoDecimalPlaces(decimal amount)
    {
        return amount == decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
