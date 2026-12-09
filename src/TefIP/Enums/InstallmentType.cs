using System.Diagnostics.CodeAnalysis;

namespace TefIP;

public enum InstallmentType
{
    [SuppressMessage("Naming", "CA1720", Justification = "Mirrors the wire value single.")]
    Single,
    Seller,
    Buyer,
}
