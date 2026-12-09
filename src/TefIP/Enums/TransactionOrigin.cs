namespace TefIP;

/// <summary>Who started a charge or reversal: a request to the API or the operator on the terminal.</summary>
public enum TransactionOrigin
{
    Api,
    Terminal,
}
