using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>An item of the sale. The terminal shows <paramref name="Total"/> as given and does not recalculate it.</summary>
/// <param name="Id">Your id for the item. It addresses the item later, so it cannot be <c>clear</c>.</param>
public sealed record SaleItem(string Id, string Code, string Description, decimal Quantity, decimal UnitPrice, decimal Total)
{
    public bool Canceled { get; init; }

    /// <summary>The discount on this item, in BRL.</summary>
    public decimal? Discount { get; init; }

    /// <summary>The addition on this item, in BRL.</summary>
    public decimal? Addition { get; init; }

    public string? AdditionalInfo { get; init; }

    internal static SaleItem Read(JsonFields json) =>
        new(json.Text("id"), json.Text("code"), json.Text("description"), json.Number("quantity"), json.Number("unitPrice"), json.Number("total"))
        {
            Canceled = json.OptionalFlag("canceled") ?? false,
            Discount = json.OptionalNumber("discount"),
            Addition = json.OptionalNumber("addition"),
            AdditionalInfo = json.OptionalText("additionalInfo"),
        };

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("id", Id);
        writer.WriteString("code", Code);
        writer.WriteString("description", Description);
        writer.WriteNumber("quantity", Quantity);
        writer.WriteNumber("unitPrice", UnitPrice);
        writer.WriteNumber("total", Total);
        writer.WriteOptional("canceled", Canceled ? true : null);
        writer.WriteOptional("discount", Discount);
        writer.WriteOptional("addition", Addition);
        writer.WriteOptional("additionalInfo", AdditionalInfo);
    }
}
