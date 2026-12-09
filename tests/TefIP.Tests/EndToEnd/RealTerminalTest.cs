using System;
using TefIP.Testing.EndToEnd;
using Xunit;

namespace TefIP.Tests.EndToEnd;

public sealed class RealTerminalTest
{
    [Theory]
    [InlineData("http://127.0.0.1:9050")]
    [InlineData("http://localhost:9050/")]
    public void RefusesTheTefIPOfThisMachine(string url)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => RealTerminal.Checked(url));
        Assert.Contains("9050", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsAnotherLoopbackPort()
    {
        Assert.Equal("http://127.0.0.1:51234", RealTerminal.Checked("http://127.0.0.1:51234"));
    }
}
