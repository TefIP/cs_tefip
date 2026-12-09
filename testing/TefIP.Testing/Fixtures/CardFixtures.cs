namespace TefIP.Testing.Fixtures;

public static class CardFixtures
{
    public const string ReferenceId = "PDV-0091";

    public const string PaidCard = """
        {"id":"0193a5b4-0001","referenceId":"PDV-0091","type":"payment","status":"completed","description":"Mesa 12",
        "amount":60,"createdAt":1763560000,"updatedAt":1763560100,
        "lastAttempt":{"attemptId":"0193a5b4-00a1","outcome":"succeeded","message":null,"finishedAt":1763560100},
        "result":{"charge":{"transactionReferenceId":"0193a5b4-00a1","chargedTotal":100,"groupCardIds":["0193a5b4-0001","0193a5b4-0002"],
        "groupReferenceIds":["PDV-0091","PDV-0092"],"nsu":"123","cAut":"456","tBand":"01","tPag":"03","acquirer":"Getnet",
        "installments":1,"installmentType":"single"}}}
        """;

    public const string PendingCard = """
        {"id":"0193a5b4-0003","referenceId":"Mesa 12/A","type":"print_text","status":"pending","createdAt":1763560000,
        "updatedAt":1763560000,"lastAttempt":null}
        """;

    public const string AnsweredCard = """
        {"id":"0193a5b4-0004","referenceId":"ASK-1","type":"ask_form","status":"completed","createdAt":1763560000,
        "updatedAt":1763560100,"lastAttempt":{"attemptId":"a1","outcome":"succeeded","finishedAt":1763560100},
        "result":{"answers":[{"id":1,"value":"2","displayValue":"Opção B"},{"id":2,"value":"Maria"}]}}
        """;

    public const string ReversedCard = """
        {"id":"0193a5b4-0005","referenceId":"EST-1","type":"reversal","status":"completed","createdAt":1763560000,
        "updatedAt":1763560100,"lastAttempt":{"attemptId":"a2","outcome":"succeeded","finishedAt":1763560100},
        "result":{"reversal":{"transactionReferenceId":"0193a5b4-00a1","alreadyReversed":false},"resolvedExternally":false}}
        """;

    public const string CardWithUnknownStatus = """
        {"id":"x","referenceId":"PDV-0091","type":"payment","status":"archived","createdAt":1763560000,"updatedAt":1763560000,"lastAttempt":null}
        """;

    public static CardRequest[] EveryOrder() =>
    [
        CardRequest.Payment("PDV-1", 60.00m, CardPaymentType.Credit, 3, InstallmentType.Seller, new System.Collections.Generic.Dictionary<string, object?> { ["table"] = 12 }, "Mesa 12"),
        CardRequest.ReversalOfCard("R-1", "PDV-1", "Estorno"),
        CardRequest.ReversalOfTransaction("R-2", "venda-1"),
        CardRequest.PrintText("P-1", PrintFixtures.Receipt()),
        CardRequest.PrintImage("P-2", [1, 2, 3]),
        CardRequest.PrintXml("P-3", "<nfeProc/>"),
        CardRequest.PrintAcbr("P-4", "</ce>Olá"),
        CardRequest.Ask("A-1", new AskRequest(AskFixtures.ChoiceQuestion(), AskFixtures.AllParameters())),
        CardRequest.AskForm("A-2", new AskFormRequest(AskFixtures.AllQuestions(), AskFixtures.AllParameters())),
        CardRequest.Notification("N-1", new NotificationRequest("Pedido", "Mesa 12")),
        CardRequest.DisplayText("D-1", new DisplayTextRequest(PrintFixtures.Receipt()) { BackgroundColor = "#003366", ShowCloseButton = false }),
        CardRequest.DisplayImage("D-2", new DisplayImageRequest("https://example.com/a.png") { ShowCloseButton = true }),
    ];
}
