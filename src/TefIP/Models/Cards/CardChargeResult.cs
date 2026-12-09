using System.Collections.Generic;
using TefIP.Internal;

namespace TefIP;

/// <summary>The charge that completed one or more payment orders charged together.</summary>
/// <param name="ChargedTotal">The total charged, in BRL.</param>
/// <param name="GroupCardIds">The ids of the orders charged together.</param>
/// <param name="GroupReferenceIds">Their reference ids, in the same order.</param>
public sealed record CardChargeResult(
    string TransactionReferenceId,
    decimal ChargedTotal,
    IReadOnlyList<string> GroupCardIds,
    IReadOnlyList<string> GroupReferenceIds,
    string? Nsu,
    string? CAut,
    string? TBand,
    string? TPag,
    string? Acquirer,
    int Installments,
    InstallmentType InstallmentType)
{
    internal static CardChargeResult Read(JsonFields json) =>
        new(
            json.Text("transactionReferenceId"),
            json.Number("chargedTotal"),
            json.Texts("groupCardIds"),
            json.Texts("groupReferenceIds"),
            json.OptionalText("nsu"),
            json.OptionalText("cAut"),
            json.OptionalText("tBand"),
            json.OptionalText("tPag"),
            json.OptionalText("acquirer"),
            json.Int32("installments"),
            json.Enum("installmentType", Wire.InstallmentTypes));
}
