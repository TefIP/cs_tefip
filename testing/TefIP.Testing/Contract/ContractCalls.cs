using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;

namespace TefIP.Testing.Contract;

public static class ContractCalls
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];

    public static IReadOnlyList<ContractCall> All { get; } =
    [
        Call("status", Json(DeviceFixtures.Status), client => client.Status.GetAsync()),
        Call("info", Json(DeviceFixtures.Info), client => client.Info.GetAsync()),
        Call("restart", Json(DeviceFixtures.Status), client => client.Restart.PostAsync()),
        Call("transaction getAll", Json("[" + TransactionFixtures.Row + "]"), client => client.Transaction.GetAllAsync()),
        Call("transaction post", Json(TransactionFixtures.Response), client => client.Transaction.PostAsync(TransactionFixtures.Request(), TransactionFixtures.CallerName)),
        Call("transaction post with details", Json(TransactionFixtures.Response), client => client.Transaction.PostAsync(
            new TransactionRequest(TransactionType.Credit, 300.00m, "ORDER-2", 3, InstallmentType.Seller, new Dictionary<string, object?> { ["table"] = 12 }))),
        Call("transaction get", Json(TransactionFixtures.Row), client => client.Transaction.GetAsync(TransactionFixtures.ReferenceId)),
        Call("reversal", Json(TransactionFixtures.Response), client => client.Reversal.PostAsync(TransactionFixtures.ReferenceId, TransactionFixtures.CallerName)),
        Call("print image", Json(DeviceFixtures.Success), client => client.PrintImage.PostAsync(Png)),
        Call("print text", Json(DeviceFixtures.Success), client => client.PrintText.PostAsync(PrintFixtures.Receipt())),
        Call("print xml", Json(DeviceFixtures.Success), client => client.PrintXml.PostAsync("<nfeProc/>")),
        Call("print acbr", Json(DeviceFixtures.Success), client => client.PrintAcbr.PostAsync("</ce>Olá")),
        Call("display image bytes", Json(DeviceFixtures.Success), client => client.DisplayImage.PostAsync(Png, showCloseButton: false)),
        Call("display image source", Json(DeviceFixtures.Success), client => client.DisplayImage.PostSourceAsync(new DisplayImageRequest("https://example.com/a.png") { ShowCloseButton = true })),
        Call("display text", Json(DeviceFixtures.Success), client => client.DisplayText.PostAsync(
            new DisplayTextRequest(PrintFixtures.Receipt()) { BackgroundColor = "#003366", ShowCloseButton = true })),
        Call("display carousel", Json(DeviceFixtures.Success), client => client.DisplayCarousel.PostAsync(
            new DisplayCarouselRequest(["https://example.com/a.png"]) { IntervalMs = 3000, Transition = CarouselTransition.Fade, BackgroundColor = "white", ShowCloseButton = false })),
        Call("display clear", Json(DeviceFixtures.Success), client => client.DisplayClear.PostAsync()),
        Call("display pop", Json(DeviceFixtures.Success), client => client.DisplayPop.PostAsync()),
        Call("sale get", Json(SaleFixtures.Coupon), client => client.Sale.GetAsync()),
        Call("sale post empty", Json(SaleFixtures.EmptyCoupon), client => client.Sale.PostAsync()),
        Call("sale post", Json(SaleFixtures.Coupon), client => client.Sale.PostAsync(SaleFixtures.Data())),
        Call("sale patch", Json(SaleFixtures.Coupon), client => client.Sale.PatchAsync(SaleFixtures.Data())),
        Call("sale clear", Json(SaleFixtures.EmptyCoupon), client => client.Sale.ClearAsync()),
        Call("sale item post", Json(SaleFixtures.Item), client => client.SaleItem.PostAsync(SaleFixtures.FullItem())),
        Call("sale item patch", Json(SaleFixtures.Item), client => client.SaleItem.PatchAsync("ITEM-001", SaleFixtures.FullItem())),
        Call("sale item delete", Json(SaleFixtures.Coupon), client => client.SaleItem.DeleteAsync("ITEM-001")),
        Call("sale item cancel", Json(SaleFixtures.Coupon), client => client.SaleItem.CancelAsync("ITEM-001")),
        Call("sale item clear", Json(SaleFixtures.Coupon), client => client.SaleItem.ClearAsync()),
        Call("sale payment post", Json(SaleFixtures.Payment), client => client.SalePayment.PostAsync(SaleFixtures.FullPayment())),
        Call("sale payment clear", Json(SaleFixtures.Coupon), client => client.SalePayment.ClearAsync()),
        Call("sale payment patch", Json(SaleFixtures.Payment), client => client.SalePayment.PatchAsync("PGTO-001", SaleFixtures.FullPayment())),
        Call("sale payment delete", Json(SaleFixtures.Coupon), client => client.SalePayment.DeleteAsync("PGTO-001")),
        Call("sale discount post", Json(SaleFixtures.Adjustment), client => client.SaleDiscount.PostAsync(SaleFixtures.FullAdjustment())),
        Call("sale discount clear", Json(SaleFixtures.Coupon), client => client.SaleDiscount.ClearAsync()),
        Call("sale discount patch", Json(SaleFixtures.Adjustment), client => client.SaleDiscount.PatchAsync("DESC-001", SaleFixtures.FullAdjustment())),
        Call("sale discount delete", Json(SaleFixtures.Coupon), client => client.SaleDiscount.DeleteAsync("DESC-001")),
        Call("sale addition post", Json(SaleFixtures.Adjustment), client => client.SaleAddition.PostAsync(SaleFixtures.FullAdjustment())),
        Call("sale addition clear", Json(SaleFixtures.Coupon), client => client.SaleAddition.ClearAsync()),
        Call("sale addition patch", Json(SaleFixtures.Adjustment), client => client.SaleAddition.PatchAsync("DESC-001", SaleFixtures.FullAdjustment())),
        Call("sale addition delete", Json(SaleFixtures.Coupon), client => client.SaleAddition.DeleteAsync("DESC-001")),
        Call("sale finalize", Json(DeviceFixtures.Success), client => client.SaleFinalize.PostAsync()),
        Call("sale finalize with options", Json(DeviceFixtures.Success), client => client.SaleFinalize.PostAsync(new SaleClosingOptions { ShowResultScreen = true, MessageInterval = 3 })),
        Call("sale cancel", Json(DeviceFixtures.Success), client => client.SaleCancel.PostAsync(new SaleClosingOptions { ShowResultScreen = false, MessageInterval = 0 })),
        Call("ask", Json(AskFixtures.Answer), client => client.Ask.PostAsync(new AskRequest(AskFixtures.ChoiceQuestion(), AskFixtures.AllParameters()))),
        Call("ask form", Json(AskFixtures.Answers), client => client.AskForm.PostAsync(new AskFormRequest(AskFixtures.AllQuestions(), AskFixtures.AllParameters()))),
        Call("ask cancel", Json(AskFixtures.CancelSuccess), client => client.AskCancel.PostAsync()),
        Call("logs", Json(LogFixtures.Entries), client => client.Log.GetAllAsync(LogFixtures.Filter(), "falha", includeDetails: true)),
        Call("logs zip", transport => transport.ReplyBytes([[0x50, 0x4B]]), client => client.Log.DownloadZipAsync(LogFixtures.Filter())),
        Call("logs stream", transport => transport.ReplyChunks([LogFixtures.FirstEvent + "\n\n"]), client => FirstAsync(client.Log.StreamAsync())),
        Call("notification", Json(DeviceFixtures.Success), client => client.Notification.PostAsync(new NotificationRequest("Pedido", "Mesa 12"))),
        .. CardFixtures.EveryOrder().Select(order => Call("card post " + order.Type + " " + order.ReferenceId, Json(CardFixtures.PendingCard), client => client.Card.PostAsync(order))),
        Call("card get", Json(CardFixtures.PaidCard), client => client.Card.GetAsync("Mesa 12/A")),
        Call("card delete", Json(CardFixtures.PendingCard), client => client.Card.DeleteAsync(CardFixtures.ReferenceId)),
        Call("card complete", Json(CardFixtures.PendingCard), client => client.Card.CompleteAsync(CardFixtures.ReferenceId)),
    ];

    private static ContractCall Call(string name, Action<FakeTransport> reply, Func<TefIPClient, Task> send) => new(name, reply, send);

    private static Action<FakeTransport> Json(string json) => transport => transport.ReplyJson(json);

    private static async Task FirstAsync(IAsyncEnumerable<LogEntry> stream)
    {
        await foreach (var _ in stream.ConfigureAwait(false))
        {
            return;
        }

        throw new InvalidOperationException("The log stream returned no entry");
    }
}
