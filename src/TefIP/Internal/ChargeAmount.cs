namespace TefIP.Internal;

internal static class ChargeAmount
{
    private const decimal Limit = 100_000_000_000m;

    internal static decimal Check(decimal value, string field)
    {
        var hasCentsOnly = decimal.Round(value, 2) == value;
        if (value > 0 && value < Limit && hasCentsOnly)
        {
            return value;
        }

        throw new TefIPValidationException($"{field} must be a positive BRL amount below 100000000000 with at most 2 decimals");
    }
}
