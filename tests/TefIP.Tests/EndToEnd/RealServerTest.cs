using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Testing.EndToEnd;
using Xunit;

namespace TefIP.Tests.EndToEnd;

public sealed class RealServerTest
{
    [RealTerminalFact]
    public async Task ReadsTheStatusAndTheInfo()
    {
        var tefip = RealTerminal.Client();
        Assert.True((await tefip.Status.GetAsync()).UptimeSeconds >= 0);
        Assert.False((await tefip.Info.GetAsync()).IsBusy);
    }

    [RealTerminalFact]
    public async Task ChargesOnceReadsTheRowBackAndReversesIt()
    {
        var tefip = RealTerminal.Client();
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);

        var approval = await tefip.Transaction.PostAsync(RealTerminalFixtures.Charge(), RealTerminalFixtures.CallerName, RealTerminal.Timeout);
        var stored = await tefip.Transaction.GetAsync(RealTerminalFixtures.ChargeReferenceId);

        Assert.Equal("000123", approval.Nsu);
        Assert.Equal(RealTerminalFixtures.ChargeReferenceId, stored.ReferenceId);
        Assert.Equal(300m, stored.Amount);
        Assert.Equal(PaymentMethod.Credit, stored.Type);
        Assert.Equal(TransactionStatus.Paid, stored.TransactionStatus);
        Assert.Equal(TransactionOrigin.Api, stored.ChargeOrigin);
        Assert.Equal(RealTerminalFixtures.CallerName, stored.ChargeIdentification);
        Assert.InRange(stored.CreatedAt!.Value, before, DateTimeOffset.UtcNow.AddSeconds(5));
        Assert.Contains(RealTerminalFixtures.ChargeReferenceId, (await tefip.Transaction.GetAllAsync()).Select(row => row.ReferenceId));

        var repeated = await Assert.ThrowsAsync<TefIPRequestException>(() => tefip.Transaction.PostAsync(RealTerminalFixtures.Charge(), RealTerminalFixtures.CallerName, RealTerminal.Timeout));
        Assert.Equal(403, repeated.StatusCode);
        Assert.False(repeated.OutcomeUnknown);

        await tefip.Reversal.PostAsync(RealTerminalFixtures.ChargeReferenceId, RealTerminalFixtures.ReversalCallerName, RealTerminal.Timeout);
        var reversed = await tefip.Transaction.GetAsync(RealTerminalFixtures.ChargeReferenceId);

        Assert.Equal(TransactionStatus.Cancelled, reversed.TransactionStatus);
        Assert.Equal(RealTerminalFixtures.ReversalCallerName, reversed.ReversalIdentification);
        Assert.NotNull(reversed.CancelledAt);
    }

    [RealTerminalFact]
    public async Task KeepsAReferenceIdWithSpaceAndSlashOnTheOrderQueue()
    {
        var tefip = RealTerminal.Client();

        var created = await tefip.Card.PostAsync(RealTerminalFixtures.PaymentCard());
        var again = await tefip.Card.PostAsync(RealTerminalFixtures.PaymentCard());
        var read = await tefip.Card.GetAsync(RealTerminalFixtures.CardReferenceId);
        var cancelled = await tefip.Card.DeleteAsync(RealTerminalFixtures.CardReferenceId);

        Assert.Equal(RealTerminalFixtures.CardReferenceId, created.ReferenceId);
        Assert.Equal(created.Id, again.Id);
        Assert.Equal(created.Id, read.Id);
        Assert.Equal(CardType.Payment, read.Type);
        Assert.Equal(150.9m, read.Amount);
        Assert.Equal(CardStatus.Pending, read.Status);
        Assert.Equal(CardStatus.Cancelled, cancelled.Status);
    }

    [RealTerminalFact]
    public async Task CompletesAnOrderResolvedOutsideTheTerminal()
    {
        var tefip = RealTerminal.Client();
        await tefip.Card.PostAsync(RealTerminalFixtures.PrintCard());

        var completed = await tefip.Card.CompleteAsync(RealTerminalFixtures.PrintCardReferenceId);

        Assert.Equal(CardStatus.Completed, completed.Status);
        Assert.True(completed.Result?.ResolvedExternally);
    }

    [RealTerminalFact]
    public async Task RunsASaleFromOpeningToFinalizing()
    {
        var tefip = RealTerminal.Client();

        var opened = await tefip.Sale.PostAsync(RealTerminalFixtures.Sale());
        var item = await tefip.SaleItem.PostAsync(RealTerminalFixtures.Item());
        await tefip.SaleDiscount.PostAsync(RealTerminalFixtures.Discount());
        await tefip.SalePayment.PostAsync(RealTerminalFixtures.Payment());
        var coupon = await tefip.Sale.GetAsync();
        var conflict = await Assert.ThrowsAsync<TefIPRequestException>(() => tefip.Sale.PostAsync());
        var finalized = await tefip.SaleFinalize.PostAsync(new SaleClosingOptions { ShowResultScreen = false });
        var closed = await Assert.ThrowsAsync<TefIPRequestException>(() => tefip.Sale.GetAsync());

        Assert.Equal("João da Silva", opened.Sale.CustomerName);
        Assert.Equal(10.50m, item.Total);
        Assert.Equal("ITEM-001", coupon.Items.Single().Id);
        Assert.Equal(SalePaymentType.Pix, coupon.Payments.Single().TPag);
        Assert.Equal(10.50m, coupon.Summary.Subtotal);
        Assert.Equal(9.50m, coupon.Summary.Total);
        Assert.Equal(409, conflict.StatusCode);
        Assert.False(string.IsNullOrEmpty(finalized.Message));
        Assert.Equal(404, closed.StatusCode);
    }

    [RealTerminalFact]
    public async Task ReadsTheLogsTheTerminalRecorded()
    {
        var tefip = RealTerminal.Client();
        await tefip.Status.GetAsync();

        var logs = await tefip.Log.GetAllAsync(new LogFilter { Source = LogSource.Http, Limit = 5 }, includeDetails: false);
        var zip = await tefip.Log.DownloadZipAsync(new LogFilter { Limit = 5 });

        Assert.NotEmpty(logs);
        Assert.Equal(LogSource.Http, logs[0].Source);
        Assert.Equal("PK", Encoding.ASCII.GetString(zip, 0, 2));
    }

    [RealTerminalFact]
    public async Task StreamsTheLogsAsTheyArrive()
    {
        using var cancellation = new CancellationTokenSource(RealTerminal.Timeout);
        await foreach (var entry in RealTerminal.Client().Log.StreamAsync(cancellationToken: cancellation.Token))
        {
            Assert.Equal(LogSource.Http, entry.Source);
            Assert.True(entry.Id > 0);
            return;
        }

        Assert.Fail("The stream ended without an event");
    }

    [RealTerminalFact]
    public async Task KeepsTheStatusOfAPlainTextUnauthorizedAnswer()
    {
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => RealTerminal.AnonymousClient().Status.GetAsync());
        Assert.Equal(401, exception.StatusCode);
        Assert.False(exception.OutcomeUnknown);
    }

    [RealTerminalFact(busy: true)]
    public async Task TreatsTheBusyAnswerOfTheTerminalAsKnown()
    {
        var tefip = RealTerminal.Client();

        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => tefip.Transaction.PostAsync(RealTerminalFixtures.BusyCharge(), timeout: RealTerminal.Timeout));

        Assert.Equal(503, exception.StatusCode);
        Assert.False(exception.OutcomeUnknown);
        Assert.True((await tefip.Info.GetAsync()).IsBusy);
    }
}
