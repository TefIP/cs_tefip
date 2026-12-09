using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class ScreenAndPrintEndpointTest
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];

    [Fact]
    public async Task SendsTheImageBytesToTheScreen()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).DisplayImage.PostAsync(Png);
        Assert.Equal("/display/image", transport.LastTarget);
        Assert.Equal("application/octet-stream", transport.Last.ContentType);
        Assert.Equal(Png, transport.Last.Content?.ToArray());
    }

    [Fact]
    public async Task HidesTheCloseButtonThroughTheQuery()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).DisplayImage.PostAsync(Png, showCloseButton: false);
        Assert.Equal("/display/image?showCloseButton=false", transport.LastTarget);
    }

    [Fact]
    public async Task SendsAnImageSourceAsJson()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).DisplayImage.PostSourceAsync(new DisplayImageRequest("https://example.com/promo.png") { ShowCloseButton = false });
        Assert.Equal("""{"image":"https://example.com/promo.png","showCloseButton":false}""", transport.LastBody);
        Assert.Equal("application/json", transport.Last.ContentType);
    }

    [Fact]
    public async Task RefusesAnEmptyImageWithoutSending()
    {
        var transport = new FakeTransport();
        var client = Subject.Client(transport);
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.DisplayImage.PostAsync([]));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.PrintImage.PostAsync([]));
        await Assert.ThrowsAsync<TefIPValidationException>(() => client.DisplayImage.PostSourceAsync(new DisplayImageRequest("")));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task ShowsTextLinesWithTheScreenOptions()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        var text = new DisplayTextRequest([TextLine.Text("CAIXA LIVRE", new TextStyle { Bold = true, FontSize = 24, Alignment = TextAlignment.Center })])
        {
            BackgroundColor = "#003366",
            ShowCloseButton = true,
        };
        await Subject.Client(transport).DisplayText.PostAsync(text);
        Assert.Equal("/display/text", transport.LastTarget);
        Assert.Equal("""{"content":[{"line":{"customization":{"font_style":{"bold":true},"font_size":24,"alignment":1},"content":"CAIXA LIVRE"}}],"backgroundColor":"#003366","showCloseButton":true}""", transport.LastBody);
    }

    [Fact]
    public async Task ShowsACarousel()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        var carousel = new DisplayCarouselRequest(["https://example.com/a.png", "iVBORw0KGgo="]) { IntervalMs = 3000, Transition = CarouselTransition.Slide, BackgroundColor = "white", ShowCloseButton = false };
        await Subject.Client(transport).DisplayCarousel.PostAsync(carousel);
        Assert.Equal("/display/carousel", transport.LastTarget);
        Assert.Equal("""{"images":["https://example.com/a.png","iVBORw0KGgo="],"intervalMs":3000,"transition":"slide","backgroundColor":"white","showCloseButton":false}""", transport.LastBody);
    }

    [Fact]
    public async Task RefusesACarouselWithoutImages()
    {
        var transport = new FakeTransport();
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).DisplayCarousel.PostAsync(new DisplayCarouselRequest([])));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task ClearsAndPopsTheScreenWithoutABody()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success).ReplyJson(DeviceFixtures.Success);
        var client = Subject.Client(transport);
        await client.DisplayClear.PostAsync();
        await client.DisplayPop.PostAsync();
        Assert.Equal(["POST /display/clear", "POST /display/pop"], transport.Requests.Select(request => request.Method.Method + " " + request.Url.PathAndQuery));
        Assert.All(transport.Requests, request => Assert.Null(request.Content));
    }

    [Fact]
    public async Task PrintsEveryKindOfLine()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        var bold = new TextStyle { Bold = true, Italic = false, FontSize = 12, Alignment = TextAlignment.Right, Reverse = true, FontName = "SF Mono" };
        TextLine[] lines =
        [
            TextLine.Text("TEF IP", bold),
            TextLine.Text("Cartão", sensitiveContent: "1234"),
            TextLine.Divider(),
            TextLine.Jump(2),
            TextLine.Columns(new TextCell("PRODUTO", 70), new TextCell("R$ 5,50", 30, new TextStyle { Alignment = TextAlignment.Right })),
            TextLine.Table([new TextCell("A", 50), new TextCell("B", 50)], [[new TextCell("1"), new TextCell("2")]]),
            TextLine.QrCode("https://www.tefip.com.br", 150, QrCodeLevel.Medium),
        ];
        await Subject.Client(transport).PrintText.PostAsync(lines);
        Assert.Equal("/print/text", transport.LastTarget);
        Assert.Equal(
            """[{"line":{"customization":{"font_style":{"bold":true,"italic":false},"font_name":"SF Mono","font_size":12,"alignment":2,"reverse":true},"content":"TEF IP"}},"""
            + """{"line":{"content":"Cartão","sensive_content":"1234"}},{"line":{"divider":true}},{"line":{"jump":2}},"""
            + """{"line":{"column":[{"row":{"content":"PRODUTO","size":70}},{"row":{"customization":{"alignment":2},"content":"R$ 5,50","size":30}}]}},"""
            + """{"line":{"column":[{"header":[{"row":{"content":"A","size":50}},{"row":{"content":"B","size":50}}],"items":[[{"row":{"content":"1"}},{"row":{"content":"2"}}]]}]}},"""
            + """{"line":{"qrcode":{"size":150,"content":"https://www.tefip.com.br","level":"M"}}}]""",
            transport.LastBody);
    }

    [Fact]
    public void RefusesLinesThatCannotBePrinted()
    {
        Assert.Throws<TefIPValidationException>(() => TextLine.Jump(0));
        Assert.Throws<TefIPValidationException>(() => TextLine.Columns());
        Assert.Throws<TefIPValidationException>(() => TextLine.Table([], [[new TextCell("1")]]));
        Assert.Throws<TefIPValidationException>(() => TextLine.QrCode("x", level: (QrCodeLevel)9));
    }

    [Fact]
    public async Task RefusesAnEmptyReceiptWithoutSending()
    {
        var transport = new FakeTransport();
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).PrintText.PostAsync([]));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task PrintsImageBytes()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).PrintImage.PostAsync(Png);
        Assert.Equal("/print/image", transport.LastTarget);
        Assert.Equal("application/octet-stream", transport.Last.ContentType);
    }

    [Theory]
    [InlineData("xml", "/print/xml", "application/text", "<nfeProc>ção</nfeProc>")]
    [InlineData("acbr", "/print/acbr", "text/plain", "</ce>Olá")]
    public async Task PrintsADocumentAsUtf8TextWithItsContentType(string kind, string path, string contentType, string document)
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        var client = Subject.Client(transport);
        await (kind == "xml" ? client.PrintXml : client.PrintAcbr).PostAsync(document);
        Assert.Equal(path, transport.LastTarget);
        Assert.Equal(contentType, transport.Last.ContentType);
        Assert.Equal(Encoding.UTF8.GetBytes(document), transport.Last.Content?.ToArray());
    }

    [Fact]
    public async Task SendsANotification()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Success);
        await Subject.Client(transport).Notification.PostAsync(new NotificationRequest("Novo pagamento", "Abra o app"));
        Assert.Equal("/notification", transport.LastTarget);
        Assert.Equal("""{"title":"Novo pagamento","message":"Abra o app"}""", transport.LastBody);
    }

    [Fact]
    public async Task ReportsANotificationBuildWithoutSupportAs501()
    {
        var transport = new FakeTransport().ReplyJson("""{"code":501,"message":"Notificações indisponíveis"}""", 501);
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Notification.PostAsync(new NotificationRequest("a", "b")));
        Assert.Equal(501, exception.StatusCode);
        Assert.False(exception.OutcomeUnknown);
    }
}
