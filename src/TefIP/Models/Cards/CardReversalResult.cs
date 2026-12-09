using TefIP.Internal;

namespace TefIP;

public sealed record CardReversalResult(string TransactionReferenceId, bool AlreadyReversed)
{
    internal static CardReversalResult Read(JsonFields json) =>
        new(json.Text("transactionReferenceId"), json.Flag("alreadyReversed"));
}
