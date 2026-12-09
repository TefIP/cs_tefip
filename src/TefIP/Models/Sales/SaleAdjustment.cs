using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>A discount or an addition on the whole sale.</summary>
/// <param name="Id">Your id for it. It addresses the entry later, so it cannot be <c>clear</c>.</param>
/// <param name="Value">The amount in BRL. The terminal stores it as a positive number.</param>
public sealed record SaleAdjustment(string Id, decimal Value)
{
    public string? Description { get; init; }

    public string? AdditionalInfo { get; init; }

    internal static SaleAdjustment Read(JsonFields json) =>
        new(json.Text("id"), json.Number("value"))
        {
            Description = json.OptionalText("description"),
            AdditionalInfo = json.OptionalText("additionalInfo"),
        };

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("id", Id);
        writer.WriteOptional("description", Description);
        writer.WriteNumber("value", Value);
        writer.WriteOptional("additionalInfo", AdditionalInfo);
    }
}
