using System;
using TefIP.Internal;
using Xunit;

namespace TefIP.Tests.Internal;

public sealed class ChargeAmountTest
{
    public static TheoryData<decimal> AcceptedAmounts => new()
    {
        10.15m,
        0.1m + 0.2m,
        123456789.12m,
        0.01m,
        300m,
        10.50m,
        99999999999.99m,
    };

    public static TheoryData<decimal> RefusedAmounts => new()
    {
        2.665m,
        10.001m,
        0m,
        -1m,
        0.000000001m,
        100000000000m,
        decimal.MaxValue,
    };

    [Theory]
    [MemberData(nameof(AcceptedAmounts))]
    public void ReturnsTheAmountUnchanged(decimal value)
    {
        Assert.Equal(value, ChargeAmount.Check(value, "amount"));
    }

    [Theory]
    [MemberData(nameof(RefusedAmounts))]
    public void ThrowsTefIPValidationExceptionForAnAmountThatCannotBeCharged(decimal value)
    {
        Assert.Throws<TefIPValidationException>(() => ChargeAmount.Check(value, "amount"));
    }

    [Fact]
    public void NamesTheFieldAndTheExpectedShapeWithoutTheReceivedValue()
    {
        var exception = Assert.Throws<TefIPValidationException>(() => ChargeAmount.Check(10.001m, "payload.amount"));
        Assert.Equal("payload.amount must be a positive BRL amount below 100000000000 with at most 2 decimals", exception.Message);
        Assert.DoesNotContain("10.001", exception.Message, StringComparison.Ordinal);
    }
}
