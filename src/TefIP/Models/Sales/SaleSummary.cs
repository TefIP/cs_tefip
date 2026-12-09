using TefIP.Internal;

namespace TefIP;

/// <summary>The totals the terminal calculated, in BRL.</summary>
/// <param name="Subtotal">The sum of the totals of the items not canceled.</param>
/// <param name="Discount">The sum of the sale discounts.</param>
/// <param name="ItemDiscount">The sum of the item discounts.</param>
/// <param name="ItemAddition">The sum of the item additions.</param>
/// <param name="Surcharge">The sum of the sale additions.</param>
/// <param name="Total">Subtotal minus sale discounts plus sale additions, or the total set on the sale.</param>
public sealed record SaleSummary(decimal Subtotal, decimal Discount, decimal ItemDiscount, decimal ItemAddition, decimal Surcharge, decimal Total)
{
    internal static SaleSummary Read(JsonFields json) =>
        new(
            json.Number("subtotal"),
            json.Number("discount"),
            json.Number("itemDiscount"),
            json.Number("itemAddition"),
            json.Number("surcharge"),
            json.Number("total"));
}
