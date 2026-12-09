using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>The header of the sale on the customer screen. The terminal does not validate any field.</summary>
public sealed record SaleData
{
    public string? CustomerDocument { get; init; }

    public string? CustomerName { get; init; }

    public string? SellerName { get; init; }

    /// <summary>Free text such as a table or tab number.</summary>
    public string? AdditionalInfo { get; init; }

    /// <summary>When set, replaces the total the terminal calculates.</summary>
    public decimal? Total { get; init; }

    internal static SaleData Read(JsonFields json) =>
        new()
        {
            CustomerDocument = json.OptionalText("customerDocument"),
            CustomerName = json.OptionalText("customerName"),
            SellerName = json.OptionalText("sellerName"),
            AdditionalInfo = json.OptionalText("additionalInfo"),
            Total = json.OptionalNumber("total"),
        };

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteOptional("customerDocument", CustomerDocument);
        writer.WriteOptional("customerName", CustomerName);
        writer.WriteOptional("sellerName", SellerName);
        writer.WriteOptional("additionalInfo", AdditionalInfo);
        writer.WriteOptional("total", Total);
    }
}
