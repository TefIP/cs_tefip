using System.Collections.Generic;
using TefIP.Internal;

namespace TefIP;

/// <param name="Charge">The charge that completed a payment order.</param>
/// <param name="Reversal">The reversal that completed a reversal order.</param>
/// <param name="Answers">The answers of an ask or form order.</param>
/// <param name="ResolvedExternally"><see langword="true"/> when the order was completed outside the queue.</param>
public sealed record CardResult(
    CardChargeResult? Charge,
    CardReversalResult? Reversal,
    IReadOnlyList<Answer>? Answers,
    bool? ResolvedExternally)
{
    internal static CardResult Read(JsonFields json) =>
        new(
            json.OptionalObject("charge") is { } charge ? CardChargeResult.Read(charge) : null,
            json.OptionalObject("reversal") is { } reversal ? CardReversalResult.Read(reversal) : null,
            json.OptionalList("answers", Answer.Read),
            json.OptionalFlag("resolvedExternally"));
}
