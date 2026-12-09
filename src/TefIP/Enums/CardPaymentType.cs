namespace TefIP;

/// <summary>The payment type of a queued charge. Leave it out to let the operator choose on the terminal.</summary>
public enum CardPaymentType
{
    Credit,
    Debit,
    VoucherFood,
    VoucherMeal,
    VoucherFuel,
    Pix,
}
