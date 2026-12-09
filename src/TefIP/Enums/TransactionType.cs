namespace TefIP;

/// <summary>The payment type of a charge, sent as its fiscal tPag code.</summary>
public enum TransactionType
{
    Money,
    Credit,
    Debit,
    VoucherFood,
    VoucherMeal,
    VoucherFuel,
    Pix,
}
