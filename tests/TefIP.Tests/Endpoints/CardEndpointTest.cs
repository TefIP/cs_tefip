using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class CardEndpointTest
{
    public static TheoryData<string, string> OrdersAndPayloads => new()
    {
        { "reversalOfCard", """{"referenceId":"R-1","type":"reversal","payload":{"cardReferenceId":"PDV-0091"}}""" },
        { "reversalOfTransaction", """{"referenceId":"R-1","type":"reversal","payload":{"transactionReferenceId":"venda-1"}}""" },
        { "printText", """{"referenceId":"R-1","type":"print_text","payload":{"content":[{"line":{"content":"Olá"}}]}}""" },
        { "printImage", """{"referenceId":"R-1","type":"print_image","payload":{"image":"AQID"}}""" },
        { "printXml", """{"referenceId":"R-1","type":"print_xml","payload":{"xml":"<nfeProc/>"}}""" },
        { "printAcbr", """{"referenceId":"R-1","type":"print_acbr","payload":{"content":"</ce>Olá"}}""" },
        { "ask", """{"referenceId":"R-1","type":"ask","payload":{"parameters":{},"question":{"id":1,"question":"Qual o seu nome?","type":"TEXT","required":true}}}""" },
        { "askForm", """{"referenceId":"R-1","type":"ask_form","payload":{"parameters":{"buttonText":"OK"},"questions":[{"id":1,"question":"Qual o seu nome?","type":"TEXT","required":true}]}}""" },
        { "notification", """{"referenceId":"R-1","type":"notification","payload":{"title":"Pedido","message":"Mesa 12"}}""" },
        { "displayText", """{"referenceId":"R-1","type":"display_text","payload":{"content":[{"line":{"content":"Olá"}}],"showCloseButton":false}}""" },
        { "displayImage", """{"referenceId":"R-1","type":"display_image","payload":{"image":"https://example.com/a.png","showCloseButton":true}}""" },
    };

    [Fact]
    public async Task PostsAPaymentOrderAndReadsTheCharge()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.PaidCard);
        var request = CardRequest.Payment(CardFixtures.ReferenceId, 60.00m, CardPaymentType.Credit, 3, InstallmentType.Seller, description: "Mesa 12");
        var card = await Subject.Client(transport).Card.PostAsync(request);
        Assert.Equal("""{"referenceId":"PDV-0091","type":"payment","description":"Mesa 12","payload":{"amount":60.00,"tPag":"03","installments":3,"installmentType":"seller"}}""", transport.LastBody);
        Assert.Equal("POST", transport.Last.Method.Method);
        Assert.Equal("/card", transport.LastTarget);
        Assert.Equal(CardStatus.Completed, card.Status);
        Assert.Equal(CardType.Payment, card.Type);
        Assert.Equal(60m, card.Amount);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1763560100), card.UpdatedAt);
        Assert.Equal(CardAttemptOutcome.Succeeded, card.LastAttempt?.Outcome);
        Assert.Equal(100m, card.Result?.Charge?.ChargedTotal);
        Assert.Equal(["PDV-0091", "PDV-0092"], card.Result?.Charge?.GroupReferenceIds);
        Assert.Equal(InstallmentType.Single, card.Result?.Charge?.InstallmentType);
    }

    [Fact]
    public async Task LeavesOutThePaymentTypeSoTheOperatorChoosesIt()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.PaidCard);
        var details = new Dictionary<string, object?> { ["table"] = 12 };
        await Subject.Client(transport).Card.PostAsync(CardRequest.Payment("PDV-1", 10.5m, details: details));
        Assert.Equal("""{"referenceId":"PDV-1","type":"payment","payload":{"amount":10.5,"installments":1,"installmentType":"single","details":{"table":12}}}""", transport.LastBody);
    }

    [Theory]
    [MemberData(nameof(OrdersAndPayloads))]
    public async Task PostsEachOrderTypeWithItsPayload(string order, string expected)
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.PendingCard);
        await Subject.Client(transport).Card.PostAsync(Order(order));
        Assert.Equal(expected, transport.LastBody);
    }

    [Fact]
    public void RefusesAnInstallmentPlanWithoutPaymentType()
    {
        var exception = Assert.Throws<TefIPValidationException>(() => CardRequest.Payment("PDV-1", 10m, installments: 3, installmentType: InstallmentType.Buyer));
        Assert.Equal("paymentType is required with installmentType buyer", exception.Message);
    }

    [Fact]
    public void RefusesAPaymentAmountWithMoreThanTwoDecimals()
    {
        var exception = Assert.Throws<TefIPValidationException>(() => CardRequest.Payment("PDV-1", 10.001m));
        Assert.StartsWith("payload.amount must be", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    public void RefusesAReferenceIdThatCannotBeAddressed(string referenceId)
    {
        Assert.Throws<TefIPValidationException>(() => CardRequest.PrintXml(referenceId, "<nfeProc/>"));
    }

    [Fact]
    public void RefusesAReferenceIdLongerThanSixtyFourCharacters()
    {
        Assert.Throws<TefIPValidationException>(() => CardRequest.PrintXml(new string('a', 65), "<nfeProc/>"));
    }

    [Fact]
    public void RefusesADescriptionLongerThanEightyCharacters()
    {
        Assert.Throws<TefIPValidationException>(() => CardRequest.PrintXml("R-1", "<nfeProc/>", new string('a', 81)));
    }

    [Fact]
    public void KeepsThePayloadOutOfToString()
    {
        var text = CardRequest.Payment("PDV-1", 123.45m, description: "Mesa 12").ToString();
        Assert.Equal("CardRequest { Type = Payment }", text);
    }

    [Fact]
    public async Task PercentEncodesTheReferenceIdOnGetDeleteAndComplete()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.PendingCard).ReplyJson(CardFixtures.PendingCard).ReplyJson(CardFixtures.PendingCard);
        var client = Subject.Client(transport);
        var card = await client.Card.GetAsync("Mesa 12/A");
        await client.Card.DeleteAsync("Balcão#1");
        await client.Card.CompleteAsync("100%");
        Assert.Equal(["GET /card/Mesa%2012%2FA", "DELETE /card/Balc%C3%A3o%231", "POST /card/100%25/complete"], transport.Requests.Select(request => request.Method.Method + " " + request.Url.PathAndQuery));
        Assert.Null(card.LastAttempt);
        Assert.Null(card.Result);
        Assert.Null(card.Description);
        Assert.Null(card.Amount);
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("")]
    public async Task RefusesADotSegmentReferenceIdWithoutSending(string referenceId)
    {
        var transport = new FakeTransport();
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).Card.GetAsync(referenceId));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task ReadsTheAnswersOfAnAskOrder()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.AnsweredCard);
        var answers = (await Subject.Client(transport).Card.GetAsync("ASK-1")).Result?.Answers;
        Assert.Equal([new Answer(1, "2", "Opção B"), new Answer(2, "Maria", "Maria")], answers);
    }

    [Fact]
    public async Task ReadsTheReversalOfAReversalOrder()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.ReversedCard);
        var result = (await Subject.Client(transport).Card.GetAsync("EST-1")).Result;
        Assert.Equal(new CardReversalResult("0193a5b4-00a1", false), result?.Reversal);
        Assert.False(result?.ResolvedExternally);
    }

    [Fact]
    public async Task ThrowsTefIPUnexpectedResponseExceptionForAStatusTheSdkDoesNotKnow()
    {
        var transport = new FakeTransport().ReplyJson(CardFixtures.CardWithUnknownStatus);
        var exception = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Subject.Client(transport).Card.GetAsync("PDV-0091"));
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task KeepsAServerErrorOfAPaymentOrderKnownBecauseQueuingChargesNothing()
    {
        var transport = new FakeTransport().ReplyText("boom", 500);
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Card.PostAsync(CardRequest.Payment("PDV-1", 1m)));
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task UsesTheConfiguredTimeoutBecauseQueuingWaitsForNobody()
    {
        var transport = new FakeTransport().Hang();
        var client = Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(100));
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => client.Card.PostAsync(CardRequest.Payment("PDV-1", 1m)));
        Assert.Equal("The request timed out after 0.1 seconds", exception.Message);
    }

    private static CardRequest Order(string order) => order switch
    {
        "reversalOfCard" => CardRequest.ReversalOfCard("R-1", "PDV-0091"),
        "reversalOfTransaction" => CardRequest.ReversalOfTransaction("R-1", "venda-1"),
        "printText" => CardRequest.PrintText("R-1", [TextLine.Text("Olá")]),
        "printImage" => CardRequest.PrintImage("R-1", [1, 2, 3]),
        "printXml" => CardRequest.PrintXml("R-1", "<nfeProc/>"),
        "printAcbr" => CardRequest.PrintAcbr("R-1", "</ce>Olá"),
        "ask" => CardRequest.Ask("R-1", new AskRequest(AskFixtures.NameQuestion())),
        "askForm" => CardRequest.AskForm("R-1", new AskFormRequest([AskFixtures.NameQuestion()], new AskParameters { ButtonText = "OK" })),
        "notification" => CardRequest.Notification("R-1", new NotificationRequest("Pedido", "Mesa 12")),
        "displayText" => CardRequest.DisplayText("R-1", new DisplayTextRequest([TextLine.Text("Olá")]) { ShowCloseButton = false }),
        "displayImage" => CardRequest.DisplayImage("R-1", new DisplayImageRequest("https://example.com/a.png") { ShowCloseButton = true }),
        _ => throw new ArgumentOutOfRangeException(nameof(order)),
    };
}
