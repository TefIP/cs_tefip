using TefIP.Internal;
using Xunit;

namespace TefIP.Tests.Internal;

public sealed class PathSegmentTest
{
    public static TheoryData<string> UnaddressableReferenceIds => new()
    {
        "",
        "PDV 1",
        "a/b",
        "a?b",
        "a#b",
        "a%b",
        "Balcão",
        ".",
        "..",
        "PDV-1\n",
        "PDV\t1",
    };

    [Fact]
    public void ReturnsAPlainSegmentWithTheCharactersThePathAccepts()
    {
        const string value = "PDV-1_a.b~c:d@e!f$g&h'i(j)k*l+m,n;o=p";
        Assert.Equal(value, PathSegment.Plain(value, "referenceId"));
    }

    [Theory]
    [MemberData(nameof(UnaddressableReferenceIds))]
    public void ThrowsTefIPValidationExceptionForAPlainSegmentThatNeedsEncoding(string value)
    {
        var exception = Assert.Throws<TefIPValidationException>(() => PathSegment.Plain(value, "referenceId"));
        Assert.Equal("referenceId must be non-empty, without spaces, accents, / ? # or %", exception.Message);
    }

    [Theory]
    [InlineData("Mesa 12/A", "Mesa%2012%2FA")]
    [InlineData("Balcão", "Balc%C3%A3o")]
    [InlineData("PDV-1", "PDV-1")]
    [InlineData("100%", "100%25")]
    public void PercentEncodesAnEncodedSegment(string value, string expected)
    {
        Assert.Equal(expected, PathSegment.Encoded(value, "referenceId"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    public void ThrowsTefIPValidationExceptionForAnEncodedSegmentThatIsEmptyOrADotSegment(string value)
    {
        var exception = Assert.Throws<TefIPValidationException>(() => PathSegment.Encoded(value, "referenceId"));
        Assert.Equal("referenceId must be non-empty and not \".\" or \"..\"", exception.Message);
    }

    [Fact]
    public void ThrowsTefIPValidationExceptionForTheSaleEntryIdClear()
    {
        var exception = Assert.Throws<TefIPValidationException>(() => PathSegment.SaleEntryId("clear"));
        Assert.StartsWith("id must not be \"clear\"", exception.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ReturnsAValidSaleEntryId()
    {
        Assert.Equal("item-1", PathSegment.SaleEntryId("item-1"));
    }

    [Fact]
    public void ThrowsTefIPValidationExceptionForASaleEntryIdThatNeedsEncoding()
    {
        Assert.Throws<TefIPValidationException>(() => PathSegment.SaleEntryId("a b"));
    }
}
