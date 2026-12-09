using System.Linq;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class SaleEndpointTest
{
    [Fact]
    public async Task OpensASaleWithAnEmptyObjectWhenNoDataIsGiven()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.EmptyCoupon);
        var coupon = await Subject.Client(transport).Sale.PostAsync();
        Assert.Equal("{}", transport.LastBody);
        Assert.Equal("/sale", transport.LastTarget);
        Assert.Equal("application/json", transport.Last.ContentType);
        Assert.Empty(coupon.Items);
        Assert.Equal(0m, coupon.Summary.Total);
    }

    [Fact]
    public async Task SendsTheSaleDataAndReadsTheWholeCoupon()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Coupon);
        var sale = new SaleData { CustomerName = "João da Silva", AdditionalInfo = "Mesa 12", Total = 17.50m };
        var coupon = await Subject.Client(transport).Sale.PostAsync(sale);
        Assert.Equal("""{"customerName":"João da Silva","additionalInfo":"Mesa 12","total":17.50}""", transport.LastBody);
        Assert.Equal("João da Silva", coupon.Sale.CustomerName);
        Assert.Null(coupon.Sale.SellerName);
        Assert.Equal(0.125m, coupon.Items[1].Quantity);
        Assert.True(coupon.Items[1].Canceled);
        Assert.Equal(0.5m, coupon.Items[0].Addition);
        Assert.Equal(SalePaymentType.Pix, coupon.Payments.Single().TPag);
        Assert.Equal("Frete", coupon.Additions.Single().AdditionalInfo);
        Assert.Equal(new SaleSummary(19.5m, 5m, 1m, 0.5m, 3m, 17.5m), coupon.Summary);
    }

    [Fact]
    public async Task GetsPatchesAndClearsTheSale()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.EmptyCoupon);
        var client = Subject.Client(transport);
        await client.Sale.GetAsync();
        await client.Sale.PatchAsync(new SaleData { SellerName = "Maria" });
        await client.Sale.ClearAsync();
        Assert.Equal(["GET /sale", "PATCH /sale", "DELETE /sale/clear"], Targets(transport));
        Assert.Null(transport.Last.Content);
    }

    [Fact]
    public async Task PostsAnItemAndReadsItBack()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Item);
        var item = SaleFixtures.NewItem() with { Discount = 1.00m, AdditionalInfo = "Cor azul" };
        var saved = await Subject.Client(transport).SaleItem.PostAsync(item);
        Assert.Equal("""{"id":"ITEM-001","code":"7891000100103","description":"Produto Exemplo","quantity":2,"unitPrice":10.00,"total":19.50,"discount":1.00,"additionalInfo":"Cor azul"}""", transport.LastBody);
        Assert.Equal("/sale/item", transport.LastTarget);
        Assert.Equal(19.5m, saved.Total);
        Assert.False(saved.Canceled);
    }

    [Fact]
    public async Task SendsCanceledOnlyWhenTheItemIsCanceled()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Item);
        await Subject.Client(transport).SaleItem.PatchAsync("ITEM-001", SaleFixtures.NewItem() with { Canceled = true });
        Assert.Contains("\"canceled\":true", transport.LastBody, System.StringComparison.Ordinal);
        Assert.Equal("PATCH /sale/item/ITEM-001", Targets(transport).Single());
    }

    [Fact]
    public async Task DeletesCancelsAndClearsItemsAndReturnsTheCoupon()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.EmptyCoupon);
        var client = Subject.Client(transport);
        await client.SaleItem.DeleteAsync("ITEM-001");
        await client.SaleItem.CancelAsync("ITEM-002");
        var coupon = await client.SaleItem.ClearAsync();
        Assert.Equal(["DELETE /sale/item/ITEM-001", "POST /sale/item/ITEM-002/cancel", "DELETE /sale/item/clear"], Targets(transport));
        Assert.Empty(coupon.Items);
    }

    [Fact]
    public async Task RefusesTheIdClearOnEveryEntryCall()
    {
        var transport = new FakeTransport();
        var client = Subject.Client(transport);
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.SaleItem.PostAsync(SaleFixtures.NewItem() with { Id = "clear" }));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.SaleItem.CancelAsync("clear"));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.SalePayment.DeleteAsync("clear"));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.SaleDiscount.PatchAsync("clear", new SaleAdjustment("clear", 1m)));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.SaleAddition.PostAsync(new SaleAdjustment("clear", 1m)));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task PostsAPaymentWithUnknownTypeByDefault()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Payment);
        var payment = await Subject.Client(transport).SalePayment.PostAsync(new SalePayment("PGTO-001", 20m));
        Assert.Equal("""{"id":"PGTO-001","tPag":"99","value":20}""", transport.LastBody);
        Assert.Equal(SalePaymentType.Unknown, payment.TPag);
    }

    [Fact]
    public async Task SendsDiscountsAndAdditionsToTheirOwnPaths()
    {
        var transport = new FakeTransport().ReplyJson(SaleFixtures.Adjustment).ReplyJson(SaleFixtures.Adjustment).ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.Coupon).ReplyJson(SaleFixtures.Coupon);
        var client = Subject.Client(transport);
        var discount = await client.SaleDiscount.PostAsync(new SaleAdjustment("DESC-001", 5m) { Description = "Fidelidade" });
        await client.SaleAddition.PatchAsync("ACRS-001", new SaleAdjustment("ACRS-001", 3m));
        await client.SaleAddition.DeleteAsync("ACRS-001");
        await client.SaleDiscount.ClearAsync();
        await client.SalePayment.ClearAsync();
        Assert.Equal("Fidelidade", discount.Description);
        Assert.Equal(["POST /sale/discount", "PATCH /sale/addition/ACRS-001", "DELETE /sale/addition/ACRS-001", "DELETE /sale/discount/clear", "DELETE /sale/payment/clear"], Targets(transport));
    }

    [Fact]
    public async Task FinalizesWithoutABodyWhenNoOptionsAreGiven()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        var response = await Subject.Client(transport).SaleFinalize.PostAsync();
        Assert.Equal("POST /sale/finalize", Targets(transport).Single());
        Assert.Null(transport.Last.Content);
        Assert.Equal("ok", response.Message);
    }

    [Fact]
    public async Task CancelsWithTheResultScreenOptions()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).SaleCancel.PostAsync(new SaleClosingOptions { ShowResultScreen = false, MessageInterval = 0 });
        Assert.Equal("POST /sale/cancel", Targets(transport).Single());
        Assert.Equal("""{"showResultScreen":false,"messageInterval":0}""", transport.LastBody);
    }

    private static string[] Targets(FakeTransport transport) =>
        transport.Requests.Select(request => request.Method.Method + " " + request.Url.PathAndQuery).ToArray();
}
