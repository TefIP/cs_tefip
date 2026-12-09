using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>The approval of a charge or reversal, as the acquirer returned it.</summary>
/// <param name="Details">Extra data from the acquirer, or <see langword="null"/>.</param>
public sealed record TransactionResponse(
    string? Nsu,
    string? Cnpj,
    string? CAut,
    string? TBand,
    string? TPag,
    string? Txid,
    string? Acquirer,
    JsonElement? Details)
{
    internal static TransactionResponse Read(JsonFields json) =>
        new(
            json.NullableText("nsu"),
            json.NullableText("cnpj"),
            json.NullableText("cAut"),
            json.NullableText("tBand"),
            json.NullableText("tPag"),
            json.NullableText("txid"),
            json.NullableText("acquirer"),
            json.NullableObject("details"));
}
