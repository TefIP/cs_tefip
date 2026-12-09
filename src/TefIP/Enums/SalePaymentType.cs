namespace TefIP;

/// <summary>The payment type shown on the sale screen, sent as its fiscal tPag code.</summary>
public enum SalePaymentType
{
    Money,
    Credit,
    Debit,
    Gift,
    VoucherFood,
    VoucherMeal,
    VoucherFuel,
    Pix,
    Unknown,
}
