using System.Collections.Generic;
using System.Text;
using TefIP.Internal;
using Xunit;

namespace TefIP.Tests.Internal;

public sealed class LineSplitterTest
{
    [Fact]
    public void JoinsLinesSplitAcrossChunksAndDropsCarriageReturns()
    {
        var splitter = new LineSplitter();
        var lines = new List<string>();
        foreach (var chunk in new[] { "a", "b\r\nc\n", "\nd" })
        {
            lines.AddRange(splitter.Push(Encoding.UTF8.GetBytes(chunk), Encoding.UTF8.GetByteCount(chunk)));
        }

        lines.AddRange(splitter.Finish());
        Assert.Equal(["ab", "c", "", "d"], lines);
    }

    [Fact]
    public void KeepsAMultiByteCharacterSplitAcrossChunks()
    {
        var splitter = new LineSplitter();
        var bytes = Encoding.UTF8.GetBytes("ção\n");
        var lines = new List<string>();
        var rest = new byte[bytes.Length - 1];
        System.Array.Copy(bytes, 1, rest, 0, rest.Length);
        lines.AddRange(splitter.Push([bytes[0]], 1));
        lines.AddRange(splitter.Push(rest, rest.Length));
        Assert.Equal(["ção"], lines);
    }

    [Fact]
    public void ReturnsNothingForAnEmptyBody()
    {
        Assert.Empty(new LineSplitter().Finish());
    }
}
