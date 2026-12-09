using System;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using TefIP.Transport;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class MoneyOutcomeTest
{
    public static TheoryData<string> MoneyCalls => new() { "charge", "reversal" };

    public static TheoryData<string, int> UnknownStatuses => Cross(408, 500, 502, 504);

    public static TheoryData<string, int> KnownStatuses => Cross(400, 401, 403, 404, 409);

    public static TheoryData<string, string> ProxyUnavailableBodies
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var call in new[] { "charge", "reversal" })
            {
                data.Add(call, "Service Unavailable");
                data.Add(call, "");
                data.Add(call, """{"message":"x"}""");
                data.Add(call, """{"code":"503","message":"x"}""");
                data.Add(call, """{"code":503.5,"message":"x"}""");
                data.Add(call, """{"code":503}""");
            }

            return data;
        }
    }

    public static TheoryData<string, string> UnreadableApprovals
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var call in new[] { "charge", "reversal" })
            {
                data.Add(call, """{"nsu":""");
                data.Add(call, """["x"]""");
                data.Add(call, "{}");
                data.Add(call, "null");
                data.Add(call, TransactionFixtures.ResponseWithoutTxid);
                data.Add(call, TransactionFixtures.ResponseWithNumericNsu);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task ExposesTheOutcomeOnTheBaseExceptionForASingleCatch(string call)
    {
        var unreadable = new FakeTransport().ReplyJson("{}");
        var refused = new FakeTransport().ReplyJson(DeviceFixtures.RefusedError, 403);
        TefIPException unknown = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Run(call, Subject.Client(unreadable)));
        TefIPException known = await Assert.ThrowsAsync<TefIPRequestException>(() => Run(call, Subject.Client(refused)));
        TefIPException invalid = Assert.Throws<TefIPValidationException>(() => new TransactionRequest(TransactionType.Pix, 0m));
        Assert.True(unknown.OutcomeUnknown);
        Assert.False(known.OutcomeUnknown);
        Assert.False(invalid.OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(UnknownStatuses))]
    public async Task IsUnknownOnATimeoutOrServerErrorStatus(string call, int status)
    {
        var transport = new FakeTransport().ReplyText("x", status);
        var failure = await RequestFailureOf(call, transport);
        Assert.True(failure.OutcomeUnknown);
        Assert.Equal(status, failure.StatusCode);
        Assert.Single(transport.Requests);
    }

    [Theory]
    [MemberData(nameof(KnownStatuses))]
    public async Task IsKnownOnAClientErrorStatus(string call, int status)
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.RefusedError, status);
        var failure = await RequestFailureOf(call, transport);
        Assert.False(failure.OutcomeUnknown);
        Assert.Equal(status, failure.StatusCode);
        Assert.Equal("recusado", failure.Message);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsKnownOnA503SentByTheTerminal(string call)
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.BusyError, 503);
        Assert.False((await RequestFailureOf(call, transport)).OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(ProxyUnavailableBodies))]
    public async Task IsUnknownOnA503FromAProxy(string call, string body)
    {
        var transport = new FakeTransport().ReplyText(body, 503);
        Assert.True((await RequestFailureOf(call, transport)).OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsUnknownWhenTheConnectionFails(string call)
    {
        var transport = new FakeTransport().Fail(new TefIPTransportException("Connection reset"));
        var failure = await RequestFailureOf(call, transport);
        Assert.Equal(TefIPRequestException.Unreachable, failure.StatusCode);
        Assert.True(failure.OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsUnknownWhenATransportOfTheCallerThrowsAnything(string call)
    {
        var transport = new FakeTransport().Fail(new InvalidOperationException("boom"));
        Assert.True((await RequestFailureOf(call, transport)).OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsUnknownWhenTheConnectionDropsDuringAnApprovedResponse(string call)
    {
        var transport = new FakeTransport().DropAfter(["{\"nsu\":"], new TefIPTransportException("Connection reset"));
        Assert.True((await RequestFailureOf(call, transport)).OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(UnreadableApprovals))]
    public async Task IsUnknownWhenTheApprovedResponseIsUnreadable(string call, string body)
    {
        var transport = new FakeTransport().ReplyText(body);
        var failure = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Run(call, Subject.Client(transport)));
        Assert.True(failure.OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsUnknownWhenTheCallerCancelsAfterSending(string call)
    {
        var transport = new FakeTransport().Hang();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var failure = await Assert.ThrowsAsync<TefIPRequestException>(() => Run(call, Subject.Client(transport), cancellationToken: cancellation.Token));
        Assert.Equal(TefIPRequestException.Unreachable, failure.StatusCode);
        Assert.True(failure.OutcomeUnknown);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task SendsNothingWhenTheTokenIsCancelledBeforeTheCall(string call)
    {
        var transport = new FakeTransport();
        var cancelled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Run(call, Subject.Client(transport), cancellationToken: cancelled));
        Assert.Empty(transport.Requests);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IgnoresTheConfiguredTimeout(string call)
    {
        var transport = new FakeTransport().ReplyJsonAfter(TimeSpan.FromMilliseconds(300), TransactionFixtures.Response);
        var response = await Run(call, Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(50)));
        Assert.Equal("123456", response.Nsu);
    }

    [Theory]
    [MemberData(nameof(MoneyCalls))]
    public async Task IsUnknownWhenTheTimeoutPassedToTheCallExpires(string call)
    {
        var transport = new FakeTransport().Hang();
        var client = Subject.Client(transport, timeout: TimeSpan.FromMinutes(5));
        var failure = await Assert.ThrowsAsync<TefIPRequestException>(() => Run(call, client, TimeSpan.FromMilliseconds(100)));
        Assert.Equal("The request timed out after 0.1 seconds", failure.Message);
        Assert.True(failure.OutcomeUnknown);
    }

    [Fact]
    public async Task KeepsAQueryFailureKnown()
    {
        var transport = new FakeTransport().ReplyText("x", 500);
        var failure = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Transaction.GetAsync(TransactionFixtures.ReferenceId));
        Assert.False(failure.OutcomeUnknown);
    }

    [Fact]
    public async Task KeepsAnUnreadableQueryKnown()
    {
        var transport = new FakeTransport().ReplyText("{}");
        var failure = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Subject.Client(transport).Transaction.GetAsync(TransactionFixtures.ReferenceId));
        Assert.False(failure.OutcomeUnknown);
    }

    private static TheoryData<string, int> Cross(params int[] statuses)
    {
        var data = new TheoryData<string, int>();
        foreach (var call in new[] { "charge", "reversal" })
        {
            foreach (var status in statuses)
            {
                data.Add(call, status);
            }
        }

        return data;
    }

    private static Task<TransactionResponse> Run(string call, TefIPClient client, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        call == "charge"
            ? client.Transaction.PostAsync(TransactionFixtures.Request(), timeout: timeout, cancellationToken: cancellationToken)
            : client.Reversal.PostAsync(TransactionFixtures.ReferenceId, timeout: timeout, cancellationToken: cancellationToken);

    private static async Task<TefIPRequestException> RequestFailureOf(string call, FakeTransport transport) =>
        await Assert.ThrowsAsync<TefIPRequestException>(() => Run(call, Subject.Client(transport)));
}
