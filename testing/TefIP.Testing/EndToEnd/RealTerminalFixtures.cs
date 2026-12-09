namespace TefIP.Testing.EndToEnd;

public static class RealTerminalFixtures
{
    public const string ChargeReferenceId = "E2E-CHARGE-1";
    public const string CallerName = "Caixa 1";
    public const string ReversalCallerName = "Gerente";
    public const string CardReferenceId = "Mesa 12/A";
    public const string PrintCardReferenceId = "E2E-PRINT-1";

    public static TransactionRequest Charge() => new(TransactionType.Credit, 300.00m, ChargeReferenceId, 3, InstallmentType.Seller);

    public static TransactionRequest BusyCharge() => new(TransactionType.Pix, 1.00m, "E2E-BUSY-1");

    public static CardRequest PaymentCard() => CardRequest.Payment(CardReferenceId, 150.90m, description: "Mesa 12");

    public static CardRequest PrintCard() => CardRequest.PrintText(PrintCardReferenceId, [TextLine.Text("Pedido 12")]);

    public static SaleData Sale() => new() { CustomerName = "João da Silva", AdditionalInfo = "Mesa 12" };

    public static SaleItem Item() => new("ITEM-001", "7891000100103", "Café", 2m, 5.25m, 10.50m);

    public static SalePayment Payment() => new("PGTO-001", 9.50m) { TPag = SalePaymentType.Pix };

    public static SaleAdjustment Discount() => new("DESC-001", 1.00m) { Description = "Fidelidade" };
}
