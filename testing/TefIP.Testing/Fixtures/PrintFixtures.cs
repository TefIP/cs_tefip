namespace TefIP.Testing.Fixtures;

public static class PrintFixtures
{
    public static TextLine[] Receipt() =>
    [
        TextLine.Text("TEF IP", new TextStyle { Bold = true, Italic = false, FontSize = 12, FontName = "SF Mono", Alignment = TextAlignment.Center, Reverse = false }),
        TextLine.Text("Cartão", sensitiveContent: "1234"),
        TextLine.Divider(),
        TextLine.Jump(2),
        TextLine.Columns(new TextCell("PRODUTO", 70), new TextCell("R$ 5,50", 30, new TextStyle { Alignment = TextAlignment.Right })),
        TextLine.Table([new TextCell("A", 50), new TextCell("B", 50)], [[new TextCell("1"), new TextCell("2")]]),
        TextLine.QrCode("https://www.tefip.com.br", 150, QrCodeLevel.High),
    ];
}
