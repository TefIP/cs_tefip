using System.Collections.Generic;
using TefIP.Internal;

namespace TefIP;

/// <summary>The active sale with all its entries and totals.</summary>
public sealed record SaleCoupon(
    SaleData Sale,
    IReadOnlyList<SaleItem> Items,
    IReadOnlyList<SalePayment> Payments,
    IReadOnlyList<SaleAdjustment> Discounts,
    IReadOnlyList<SaleAdjustment> Additions,
    SaleSummary Summary)
{
    internal static SaleCoupon Read(JsonFields json) =>
        new(
            SaleData.Read(json.Object("sale")),
            json.List("items", SaleItem.Read),
            json.List("payments", SalePayment.Read),
            json.List("discounts", SaleAdjustment.Read),
            json.List("additions", SaleAdjustment.Read),
            SaleSummary.Read(json.Object("summary")));
}
