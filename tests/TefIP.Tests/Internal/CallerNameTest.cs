using TefIP.Internal;
using Xunit;

namespace TefIP.Tests.Internal;

public sealed class CallerNameTest
{
    public static TheoryData<string> RefusedCallerNames => new()
    {
        "",
        new string('a', 65),
        "Caixa\n1",
        "Caixa 1\n",
        "Caixa\r\nX-Other: 1",
        "Balcão",
        "Caixa\t1",
    };

    [Fact]
    public void ReturnsNoHeaderWhenThereIsNoCallerName()
    {
        Assert.Empty(CallerName.Header(null));
    }

    [Fact]
    public void ReturnsTheXCallerNameHeader()
    {
        Assert.Equal("Caixa 1.a_b-c", CallerName.Header("Caixa 1.a_b-c")["X-Caller-Name"]);
    }

    [Fact]
    public void AcceptsSixtyFourCharacters()
    {
        var name = new string('a', 64);
        Assert.Equal(name, CallerName.Header(name)["X-Caller-Name"]);
    }

    [Theory]
    [MemberData(nameof(RefusedCallerNames))]
    public void ThrowsTefIPValidationExceptionForAnInvalidCallerName(string callerName)
    {
        var exception = Assert.Throws<TefIPValidationException>(() => CallerName.Header(callerName));
        Assert.Equal("callerName must be 1 to 64 characters of A-Z a-z 0-9 space . _ -", exception.Message);
    }
}
