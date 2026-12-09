using System.Globalization;
using TefIP.Internal;
using Xunit;

namespace TefIP.Tests.Internal;

public sealed class JsonBodyTest
{
    [Theory]
    [InlineData("10.5", "{\"amount\":10.5}")]
    [InlineData("10.50", "{\"amount\":10.50}")]
    [InlineData("300", "{\"amount\":300}")]
    [InlineData("0.01", "{\"amount\":0.01}")]
    public void WritesTheExactDecimal(string amount, string expected)
    {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);
        Assert.Equal(expected, JsonBody.Text(writer => writer.WriteNumber("amount", value)));
    }

    [Fact]
    public void WritesTheSameNumbersUnderACommaDecimalCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
        try
        {
            Assert.Equal("{\"amount\":0.3}", JsonBody.Text(writer => writer.WriteNumber("amount", 0.1m + 0.2m)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void KeepsUnicodeAndSlashesReadable()
    {
        Assert.Equal("{\"text\":\"Balcão/1 <a>\"}", JsonBody.Text(writer => writer.WriteString("text", "Balcão/1 <a>")));
    }
}
