namespace TefIP.Testing.Fixtures;

public static class SaleFixtures
{
    public const string Coupon = """
        {"sale":{"customerDocument":"123.456.789-00","customerName":"João da Silva","sellerName":null,"additionalInfo":"Mesa 12","total":null},
        "items":[{"id":"ITEM-001","code":"7891000100103","description":"Produto Exemplo","canceled":false,"quantity":2,"unitPrice":10,
        "discount":1,"addition":0.5,"total":19.5,"additionalInfo":null},
        {"id":"ITEM-002","code":"2","description":"Bala","canceled":true,"quantity":0.125,"unitPrice":0.1,"discount":null,"addition":null,"total":0.3}],
        "payments":[{"id":"PGTO-001","tPag":"17","description":"Pix","value":20,"additionalInfo":null}],
        "discounts":[{"id":"DESC-001","description":null,"value":5,"additionalInfo":null}],
        "additions":[{"id":"ACRS-001","description":"Taxa","value":3,"additionalInfo":"Frete"}],
        "summary":{"subtotal":19.5,"discount":5,"itemDiscount":1,"itemAddition":0.5,"surcharge":3,"total":17.5}}
        """;

    public const string EmptyCoupon = """
        {"sale":{},"items":[],"payments":[],"discounts":[],"additions":[],
        "summary":{"subtotal":0,"discount":0,"itemDiscount":0,"itemAddition":0,"surcharge":0,"total":0}}
        """;

    public const string Item = """
        {"id":"ITEM-001","code":"7891000100103","description":"Produto Exemplo","quantity":2,"unitPrice":10,"total":19.5}
        """;

    public const string Payment = """{"id":"PGTO-001","tPag":"99","description":null,"value":20,"additionalInfo":null}""";

    public const string Adjustment = """{"id":"DESC-001","description":"Fidelidade","value":5,"additionalInfo":null}""";

    public static SaleItem NewItem() => new("ITEM-001", "7891000100103", "Produto Exemplo", 2m, 10.00m, 19.50m);

    public static SaleData Data() =>
        new() { CustomerDocument = "123.456.789-00", CustomerName = "João da Silva", SellerName = "Maria", AdditionalInfo = "Mesa 12", Total = 17.50m };

    public static SaleItem FullItem() =>
        NewItem() with { Canceled = true, Discount = 1.00m, Addition = 0.50m, AdditionalInfo = "Cor azul" };

    public static SalePayment FullPayment() =>
        new("PGTO-001", 20.00m) { TPag = SalePaymentType.Pix, Description = "Pix", AdditionalInfo = "Caixa 1" };

    public static SaleAdjustment FullAdjustment() =>
        new("DESC-001", 5.00m) { Description = "Fidelidade", AdditionalInfo = "Cliente antigo" };
}
