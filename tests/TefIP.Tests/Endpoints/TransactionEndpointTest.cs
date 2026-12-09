using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class TransactionEndpointTest
{
    public static TheoryData<string> UnaddressableReferenceIds => new() { "PDV 1", "a/b", "", "a%b", "Balcão" };

    public static TheoryData<string> RefusedCallerNames => new() { "", new string('a', 65), "Caixa\n1", "Balcão" };

    [Fact]
    public async Task PostsTheChargeWithDefaultsAndTheCallerNameHeader()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Response);
        var response = await Subject.Client(transport).Transaction.PostAsync(TransactionFixtures.Request(), TransactionFixtures.CallerName);
        Assert.Equal("123456", response.Nsu);
        Assert.Equal("12345678000199", response.Cnpj);
        Assert.Equal("abc", response.Txid);
        Assert.Equal("17", response.TPag);
        Assert.Equal("stone", response.Acquirer);
        Assert.Null(response.CAut);
        Assert.Null(response.Details);
        Assert.Equal("POST", transport.Last.Method.Method);
        Assert.Equal("/transaction", transport.LastTarget);
        Assert.Equal(TransactionFixtures.CallerName, transport.Header("X-Caller-Name"));
        Assert.Equal("application/json", transport.Last.ContentType);
        Assert.Equal("""{"tPag":"17","amount":10.5,"installments":1,"installmentType":"single","referenceId":"PDV-1"}""", transport.LastBody);
    }

    [Fact]
    public async Task SendsInstallmentsAndDetails()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Response);
        var request = new TransactionRequest(
            TransactionType.Credit,
            300.00m,
            "ORDER-2",
            installments: 3,
            installmentType: InstallmentType.Seller,
            details: new Dictionary<string, object?> { ["note"] = "x", ["table"] = 12 });
        await Subject.Client(transport).Transaction.PostAsync(request);
        Assert.Equal("""{"tPag":"03","amount":300.00,"installments":3,"installmentType":"seller","referenceId":"ORDER-2","details":{"note":"x","table":12}}""", transport.LastBody);
    }

    [Fact]
    public async Task ReadsTheDetailsOfTheApproval()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.ResponseWithDetails);
        var response = await Subject.Client(transport).Transaction.PostAsync(TransactionFixtures.Request());
        Assert.Equal(1, response.Details?.GetProperty("a").GetInt32());
    }

    [Fact]
    public async Task SendsNoCallerNameHeaderWhenItIsNotGiven()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Response);
        await Subject.Client(transport).Transaction.PostAsync(TransactionFixtures.Request());
        Assert.Null(transport.Header("X-Caller-Name"));
    }

    [Fact]
    public async Task AcceptsAChargeWithoutReferenceId()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Response);
        await Subject.Client(transport).Transaction.PostAsync(new TransactionRequest(TransactionType.Pix, 1m));
        Assert.Equal("""{"tPag":"17","amount":1,"installments":1,"installmentType":"single"}""", transport.LastBody);
    }

    [Fact]
    public void RefusesAnAmountWithMoreThanTwoDecimalsBeforeSending()
    {
        Assert.Throws<TefIPValidationException>(() => new TransactionRequest(TransactionType.Pix, 10.005m));
    }

    [Theory]
    [MemberData(nameof(UnaddressableReferenceIds))]
    public void RefusesAReferenceIdThatTheTransactionRoutesCouldNotAddress(string referenceId)
    {
        Assert.Throws<TefIPValidationException>(() => new TransactionRequest(TransactionType.Pix, 1m, referenceId));
    }

    [Fact]
    public void RefusesLessThanOneInstallment()
    {
        Assert.Throws<TefIPValidationException>(() => new TransactionRequest(TransactionType.Credit, 1m, installments: 0));
    }

    [Fact]
    public void RefusesATransactionTypeThatIsNotDefined()
    {
        Assert.Throws<TefIPValidationException>(() => new TransactionRequest((TransactionType)99, 1m));
    }

    [Fact]
    public void RefusesDetailsThatAreNotJson()
    {
        var details = new Dictionary<string, object?> { ["value"] = double.NaN };
        Assert.Throws<TefIPValidationException>(() => new TransactionRequest(TransactionType.Pix, 1m, details: details));
    }

    [Fact]
    public void KeepsTheDetailsGivenWhenTheCallerChangesItsDictionaryLater()
    {
        var details = new Dictionary<string, object?> { ["a"] = 1 };
        var request = new TransactionRequest(TransactionType.Pix, 1m, details: details);
        details["b"] = 2;
        Assert.Equal("""{"a":1}""", request.Details?.GetRawText());
    }

    [Fact]
    public void KeepsTheChargeDataOutOfToString()
    {
        var text = new TransactionRequest(TransactionType.Pix, 123.45m, "SECRET-REF").ToString();
        Assert.DoesNotContain("123.45", text, StringComparison.Ordinal);
        Assert.DoesNotContain("SECRET-REF", text, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(RefusedCallerNames))]
    public async Task RefusesTheCallerNameWithoutSending(string callerName)
    {
        var transport = new FakeTransport();
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).Transaction.PostAsync(TransactionFixtures.Request(), callerName));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task ListsTransactionsWithUnixDatesEnumsAndDecodedDetails()
    {
        var transport = new FakeTransport().ReplyJson("[" + TransactionFixtures.Row + "]");
        var first = (await Subject.Client(transport).Transaction.GetAllAsync()).Single();
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1704067200), first.CreatedAt);
        Assert.Equal(TimeSpan.Zero, first.CreatedAt?.Offset);
        Assert.Null(first.CancelledAt);
        Assert.Equal(PaymentMethod.Pix, first.Type);
        Assert.Equal(TransactionStatus.Paid, first.TransactionStatus);
        Assert.Equal(InstallmentType.Single, first.InstallmentType);
        Assert.Equal(TransactionOrigin.Api, first.ChargeOrigin);
        Assert.Null(first.ReversalOrigin);
        Assert.Equal("Caixa 1", first.ChargeIdentification);
        Assert.Equal(10.5m, first.Amount);
        Assert.Equal(1, first.PaymentDetails?.GetProperty("a").GetInt32());
        Assert.Null(first.ReversalDetails);
        Assert.Equal("/transaction", transport.LastTarget);
        Assert.Equal("GET", transport.Last.Method.Method);
    }

    [Fact]
    public async Task DecodesDetailsSentAsAJsonString()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.RowWithTextDetails);
        var row = await Subject.Client(transport).Transaction.GetAsync("PDV-1");
        Assert.Equal(1, row.PaymentDetails?.GetProperty("a").GetInt32());
        Assert.Null(row.ReversalDetails);
    }

    [Fact]
    public async Task ReadsARowOfAnOlderTerminalWithoutTheNewerFields()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.RowOfAnOlderTerminal);
        var row = await Subject.Client(transport).Transaction.GetAsync("PDV-1");
        Assert.Equal(TransactionStatus.Cancelled, row.TransactionStatus);
        Assert.Equal(300m, row.Amount);
        Assert.Null(row.ChargeOrigin);
        Assert.Null(row.CancelledAt);
    }

    [Fact]
    public async Task GetsOneTransactionByReferenceId()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Row);
        await Subject.Client(transport).Transaction.GetAsync("PDV:1@~");
        Assert.Equal("/transaction/PDV:1@~", transport.LastTarget);
    }

    [Fact]
    public async Task ThrowsTefIPUnexpectedResponseExceptionForAStatusTheSdkDoesNotKnow()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.RowWithUnknownStatus);
        var exception = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Subject.Client(transport).Transaction.GetAsync("PDV-1"));
        Assert.False(exception.OutcomeUnknown);
        Assert.Contains("transactionStatus", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(UnaddressableReferenceIds))]
    public async Task RefusesAnUnaddressableReferenceIdOnQueryAndReversal(string referenceId)
    {
        var transport = new FakeTransport();
        var client = Subject.Client(transport);
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.Transaction.GetAsync(referenceId));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.Reversal.PostAsync(referenceId));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task PostsTheReversalToItsPathWithTheCallerName()
    {
        var transport = new FakeTransport().ReplyJson(TransactionFixtures.Response);
        await Subject.Client(transport).Reversal.PostAsync("PDV-1", TransactionFixtures.CallerName);
        Assert.Equal("POST", transport.Last.Method.Method);
        Assert.Equal("/transaction/PDV-1/reversal", transport.LastTarget);
        Assert.Equal(TransactionFixtures.CallerName, transport.Header("X-Caller-Name"));
        Assert.Null(transport.Last.Content);
    }
}
