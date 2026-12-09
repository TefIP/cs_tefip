namespace TefIP.Testing.Fixtures;

public static class TransactionFixtures
{
    public const string ReferenceId = "PDV-1";

    public const string CallerName = "Caixa 1";

    public const string Response = """
        {"nsu":"123456","cnpj":"12345678000199","cAut":null,"txid":"abc","tBand":null,"tPag":"17","details":null,"acquirer":"stone"}
        """;

    public const string ResponseWithoutTxid = """
        {"nsu":"123456","cnpj":"12345678000199","cAut":null,"tBand":null,"tPag":"17","details":null,"acquirer":"stone"}
        """;

    public const string ResponseWithNumericNsu = """
        {"nsu":123456,"cnpj":"12345678000199","cAut":null,"txid":"abc","tBand":null,"tPag":"17","details":null,"acquirer":"stone"}
        """;

    public const string ResponseWithDetails = """
        {"nsu":"123456","cnpj":null,"cAut":"A1","txid":null,"tBand":"01","tPag":"03","details":{"a":1},"acquirer":"getnet"}
        """;

    public const string Row = """
        {"referenceId":"PDV-1","type":"pix","transactionStatus":"paid","installmentType":"single","amount":10.5,
        "installments":1,"createdAt":1704067200,"updatedAt":1704067200,"cancelledAt":null,"nsu":"123456",
        "cnpj":"12345678000199","cAut":null,"tBand":null,"tPag":"17","txid":"abc","acquirer":"stone",
        "chargeOrigin":"api","chargeIdentification":"Caixa 1","reversalOrigin":null,"reversalIdentification":null,
        "paymentDetails":{"a":1},"reversalDetails":null}
        """;

    public const string RowWithTextDetails = """
        {"referenceId":"PDV-1","type":"pix","transactionStatus":"paid","installmentType":"single","amount":10.5,
        "installments":1,"paymentDetails":"{\"a\":1}","reversalDetails":"null"}
        """;

    public const string RowWithUnknownStatus = """
        {"referenceId":"PDV-1","type":"pix","transactionStatus":"refunded","installmentType":"single","amount":10.5,"installments":1}
        """;

    public const string RowOfAnOlderTerminal = """
        {"referenceId":"PDV-1","type":"credit","transactionStatus":"cancelled","installmentType":"seller","amount":300,
        "installments":3,"nsu":"1","createdAt":1704067200}
        """;

    public static TransactionRequest Request() => new(TransactionType.Pix, 10.5m, ReferenceId);
}
