using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>A payment shown on the sale screen. It only records the payment: it charges nothing.</summary>
/// <param name="Id">Your id for the payment. It addresses the payment later, so it cannot be <c>clear</c>.</param>
/// <param name="Value">The amount paid, in BRL.</param>
public sealed record SalePayment(string Id, decimal Value)
{
    public SalePaymentType TPag { get; init; } = SalePaymentType.Unknown;

    public string? Description { get; init; }

    public string? AdditionalInfo { get; init; }

    internal static SalePayment Read(JsonFields json) =>
        new(json.Text("id"), json.Number("value"))
        {
            TPag = json.Enum("tPag", Wire.SalePaymentTypes),
            Description = json.OptionalText("description"),
            AdditionalInfo = json.OptionalText("additionalInfo"),
        };

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("id", Id);
        writer.WriteString("tPag", Wire.SalePaymentTypes.Wire(TPag, "tPag"));
        writer.WriteOptional("description", Description);
        writer.WriteNumber("value", Value);
        writer.WriteOptional("additionalInfo", AdditionalInfo);
    }
}
