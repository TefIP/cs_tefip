using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using TefIP.Transport;
using Xunit;

namespace TefIP.Tests;

public sealed class TefIPClientTest
{
    public static TheoryData<string> InvalidBaseUrls => new()
    {
        "127.0.0.1:9050",
        "ftp://127.0.0.1",
        "http://user:secret@127.0.0.1:9050",
        "http://127.0.0.1:9050?a=1",
        "http://127.0.0.1:9050#a",
        "http://",
        "",
    };

    public static TheoryData<TimeSpan> InvalidTimeouts => new()
    {
        TimeSpan.Zero,
        TimeSpan.FromSeconds(-1),
        Timeout.InfiniteTimeSpan,
        TimeSpan.FromDays(30),
    };

    [Fact]
    public async Task Uses127001Port9050WhenNoBaseUrlIsGiven()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await new TefIPClient(transport: transport).Status.GetAsync();
        Assert.Equal("http://127.0.0.1:9050/status", transport.Last.Url.AbsoluteUri);
    }

    [Fact]
    public async Task IgnoresTrailingSlashesInTheBaseUrl()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, baseUrl: Subject.BaseUrl + "//").Status.GetAsync();
        Assert.Equal(Subject.BaseUrl + "/status", transport.Last.Url.AbsoluteUri);
    }

    [Fact]
    public async Task KeepsThePathOfARelayBaseUrl()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, baseUrl: "https://relay.example.com/t/ABCDE12345/").Status.GetAsync();
        Assert.Equal("https://relay.example.com/t/ABCDE12345/status", transport.Last.Url.AbsoluteUri);
    }

    [Theory]
    [MemberData(nameof(InvalidBaseUrls))]
    public void ThrowsTefIPValidationExceptionForABaseUrlItCannotUse(string baseUrl)
    {
        Assert.Throws<TefIPValidationException>(() => Subject.Client(new FakeTransport(), baseUrl: baseUrl));
    }

    [Fact]
    public void KeepsTheCredentialsOfARefusedBaseUrlOutOfTheMessage()
    {
        var exception = Assert.Throws<TefIPValidationException>(() => Subject.Client(new FakeTransport(), baseUrl: "http://user:secret@127.0.0.1:9050"));
        Assert.DoesNotContain("secret", exception.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(InvalidTimeouts))]
    public void ThrowsTefIPValidationExceptionForATimeoutItCannotUse(TimeSpan timeout)
    {
        Assert.Throws<TefIPValidationException>(() => Subject.Client(new FakeTransport(), timeout: timeout));
    }

    [Fact]
    public async Task RefusesAPerCallTimeoutItCannotUseWithoutSending()
    {
        var transport = new FakeTransport();
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).Status.GetAsync(TimeSpan.Zero));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task SendsBasicAuthEncodedAsUtf8()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, username: DeviceFixtures.Username, password: DeviceFixtures.Password).Status.GetAsync();
        Assert.Equal("Basic " + DeviceFixtures.EncodedCredentials, transport.Header("Authorization"));
    }

    [Fact]
    public async Task SendsNoAuthorizationWhenACredentialIsMissing()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, username: DeviceFixtures.Username).Status.GetAsync();
        Assert.Null(transport.Header("Authorization"));
    }

    [Fact]
    public async Task SendsCustomHeaders()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, headers: new Dictionary<string, string> { ["X-Store"] = "1" }).Status.GetAsync();
        Assert.Equal("1", transport.Header("X-Store"));
    }

    [Theory]
    [InlineData("X-Store", "1\r\nX-Other: 2")]
    [InlineData("X Store", "1")]
    [InlineData("", "1")]
    public void ThrowsTefIPValidationExceptionForAHeaderItCannotSend(string name, string value)
    {
        var headers = new Dictionary<string, string> { [name] = value };
        Assert.Throws<TefIPValidationException>(() => Subject.Client(new FakeTransport(), headers: headers));
    }

    [Fact]
    public void HidesTheCredentialsFromToStringAndTheDebugger()
    {
        var client = Subject.Client(
            new FakeTransport(),
            username: DeviceFixtures.Username,
            password: DeviceFixtures.Password,
            headers: new Dictionary<string, string> { ["X-Token"] = "token-value" });
        var shown = string.Join("\n", ShownTexts(client));
        Assert.DoesNotContain(DeviceFixtures.Password, shown, StringComparison.Ordinal);
        Assert.DoesNotContain(DeviceFixtures.EncodedCredentials, shown, StringComparison.Ordinal);
        Assert.DoesNotContain("token-value", shown, StringComparison.Ordinal);
        Assert.Contains("127.0.0.1:9050", client.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task HidesTheHeaderValuesOfATransportRequest()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport, username: DeviceFixtures.Username, password: DeviceFixtures.Password).Status.GetAsync();
        Assert.Equal("GET http://127.0.0.1:9050/status", transport.Last.ToString());
        Assert.DoesNotContain(DeviceFixtures.EncodedCredentials, DebuggerDisplayOf(transport.Last), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExposesTheStatusTheTerminalMessageAndTheBody()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.ConflictError, 409);
        var exception = await StatusFailureOf(transport);
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(DeviceFixtures.ConflictMessage, exception.Message);
        Assert.Equal(DeviceFixtures.ConflictError, exception.ResponseBody);
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task KeepsTheStatusOfAPlainText401()
    {
        var transport = new FakeTransport().ReplyText("Unauthorized", 401);
        var exception = await StatusFailureOf(transport);
        Assert.Equal(401, exception.StatusCode);
        Assert.Equal("Unauthorized", exception.ResponseBody);
        Assert.Equal("Unauthorized", exception.Message);
    }

    [Fact]
    public async Task DescribesAnErrorResponseWithAnEmptyBody()
    {
        var transport = new FakeTransport().ReplyText("", 404);
        Assert.Equal("HTTP 404", (await StatusFailureOf(transport)).Message);
    }

    [Fact]
    public async Task UsesStatusMinusOneWhenTheTerminalCannotBeReached()
    {
        var transport = new FakeTransport().Fail(new TefIPTransportException("Could not connect to the terminal"));
        var exception = await StatusFailureOf(transport);
        Assert.Equal(TefIPRequestException.Unreachable, exception.StatusCode);
        Assert.Equal("Could not connect to the terminal", exception.Message);
        Assert.IsType<TefIPTransportException>(exception.InnerException);
    }

    [Fact]
    public async Task KeepsTheMessageOfAForeignTransportErrorOutOfTheException()
    {
        var transport = new FakeTransport().Fail(new InvalidOperationException("http://user:secret@127.0.0.1 failed"));
        var exception = await StatusFailureOf(transport);
        Assert.Equal(TefIPRequestException.Unreachable, exception.StatusCode);
        Assert.DoesNotContain("secret", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UsesStatusMinusOneWhenTheConnectionDropsDuringTheBody()
    {
        var transport = new FakeTransport().DropAfter(["{\"sta"], new TefIPTransportException("Connection lost"));
        Assert.Equal(TefIPRequestException.Unreachable, (await StatusFailureOf(transport)).StatusCode);
    }

    [Fact]
    public async Task ThrowsTefIPUnexpectedResponseExceptionWhenASuccessBodyIsNotJson()
    {
        var transport = new FakeTransport().ReplyText("<html>");
        await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Subject.Client(transport).Status.GetAsync());
    }

    [Fact]
    public async Task ThrowsTefIPUnexpectedResponseExceptionWhenASuccessBodyMissesAField()
    {
        var transport = new FakeTransport().ReplyJson("""{"status":"running"}""");
        var exception = await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Subject.Client(transport).Status.GetAsync());
        Assert.Contains("uptimeSeconds", exception.Message, StringComparison.Ordinal);
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task NeverSendsASecondRequestAfterAFailure()
    {
        var transport = new FakeTransport().ReplyText("boom", 500);
        await StatusFailureOf(transport);
        Assert.Single(transport.Requests);
    }

    [Fact]
    public async Task ReleasesTheResponseAfterReadingIt()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status);
        await Subject.Client(transport).Status.GetAsync();
        Assert.True(transport.LastBodyStream?.Disposed);
    }

    [Fact]
    public async Task WaitsWithoutATimeLimitByDefault()
    {
        var transport = new FakeTransport().ReplyJsonAfter(TimeSpan.FromMilliseconds(300), DeviceFixtures.Status);
        Assert.Equal("running", (await Subject.Client(transport).Status.GetAsync()).Status);
    }

    [Fact]
    public async Task AppliesTheConfiguredTimeoutWhileWaitingForTheHeaders()
    {
        var transport = new FakeTransport().Hang();
        var exception = await StatusFailureOf(transport, Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(100)));
        Assert.Equal(TefIPRequestException.Unreachable, exception.StatusCode);
        Assert.Equal("The request timed out after 0.1 seconds", exception.Message);
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task AppliesTheConfiguredTimeoutWhileReadingTheBody()
    {
        var transport = new FakeTransport().HangAfter(["{\"status\":"]);
        var exception = await StatusFailureOf(transport, Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(100)));
        Assert.Equal("The request timed out after 0.1 seconds", exception.Message);
    }

    [Fact]
    public async Task PrefersThePerCallTimeout()
    {
        var transport = new FakeTransport().ReplyJsonAfter(TimeSpan.FromMilliseconds(300), DeviceFixtures.Status);
        var client = Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(50));
        Assert.Equal(1, (await client.Status.GetAsync(TimeSpan.FromSeconds(10))).UptimeSeconds);
    }

    [Fact]
    public async Task ThrowsOperationCanceledExceptionWithoutSendingWhenTheTokenIsAlreadyCancelled()
    {
        var transport = new FakeTransport();
        var cancelled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Subject.Client(transport).Status.GetAsync(cancellationToken: cancelled));
        Assert.Empty(transport.Requests);
    }

    [Fact]
    public async Task ThrowsTefIPRequestExceptionWhenTheTokenIsCancelledAfterSending()
    {
        var transport = new FakeTransport().Hang();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Status.GetAsync(cancellationToken: cancellation.Token));
        Assert.Equal(TefIPRequestException.Unreachable, exception.StatusCode);
        Assert.Equal("The request was cancelled", exception.Message);
        Assert.IsAssignableFrom<OperationCanceledException>(exception.InnerException);
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task SendsStatusInfoAndRestart()
    {
        var transport = new FakeTransport().ReplyJson(DeviceFixtures.Status).ReplyJson(DeviceFixtures.Info).ReplyJson(DeviceFixtures.Status);
        var client = Subject.Client(transport);
        var status = await client.Status.GetAsync();
        var info = await client.Info.GetAsync();
        await client.Restart.PostAsync();
        Assert.Equal("running", status.Status);
        Assert.Equal(1, status.UptimeSeconds);
        Assert.Equal("2026-01-01T00:00:00Z", status.StartedAt);
        Assert.Equal("TEF IP", info.AppName);
        Assert.Equal("America/Sao_Paulo", info.TimeZone);
        Assert.True(info.IsActive);
        Assert.False(info.IsBusy);
        Assert.Equal(["GET", "GET", "POST"], transport.Requests.Select(request => request.Method.Method));
        Assert.Equal("/restart", transport.LastTarget);
        Assert.Null(transport.Last.Content);
    }

    private static async Task<TefIPRequestException> StatusFailureOf(FakeTransport transport, TefIPClient? client = null) =>
        await Assert.ThrowsAsync<TefIPRequestException>(() => (client ?? Subject.Client(transport)).Status.GetAsync());

    private static IEnumerable<string> ShownTexts(object target)
    {
        yield return target.ToString() ?? "";
        yield return DebuggerDisplayOf(target);
        foreach (var field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
        {
            if (field.GetValue(target) is { } value && field.GetCustomAttribute<DebuggerBrowsableAttribute>()?.State != DebuggerBrowsableState.Never)
            {
                yield return value.ToString() ?? "";
                yield return DebuggerDisplayOf(value);
            }
        }
    }

    private static string DebuggerDisplayOf(object target) =>
        target.GetType().GetCustomAttribute<DebuggerDisplayAttribute>()?.Value ?? "";
}
