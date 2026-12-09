using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Testing.Server;
using TefIP.Transport;
using Xunit;

namespace TefIP.Tests.Transport;

public sealed class HttpTransportTest : IDisposable
{
    private static readonly Dictionary<string, string> NoHeaders = [];

    private readonly LocalServer _server = LocalServer.Start();

    public void Dispose() => _server.Dispose();

    [Fact]
    public async Task SendsMethodHeadersAndBodyAndReturnsStatusAndBody()
    {
        var headers = new Dictionary<string, string> { ["X-A"] = "1" };
        using var response = await SendAsync(new HttpMethod("PATCH"), LocalServerRoutes.Echo, headers, Encoding.UTF8.GetBytes("ção"), "application/json");
        var echo = await LocalServerEcho.ReadAsync(response.Body);
        Assert.Equal(201, response.StatusCode);
        Assert.Equal("PATCH", echo.Method);
        Assert.Equal("1", echo.Header("X-A"));
        Assert.Equal("ção", echo.Body);
        Assert.Equal("application/json", echo.Header("Content-Type"));
    }

    [Theory]
    [InlineData("application/text")]
    [InlineData("text/plain")]
    [InlineData("application/octet-stream")]
    public async Task SendsTheContentTypeWithoutACharset(string contentType)
    {
        using var response = await SendAsync(HttpMethod.Post, LocalServerRoutes.Echo, NoHeaders, [1, 2], contentType);
        Assert.Equal(contentType, (await LocalServerEcho.ReadAsync(response.Body)).Header("Content-Type"));
    }

    [Fact]
    public async Task SendsAnEmptyBodyWithAPostWithoutContent()
    {
        using var response = await SendAsync(HttpMethod.Post, LocalServerRoutes.Echo);
        var echo = await LocalServerEcho.ReadAsync(response.Body);
        Assert.Equal("POST", echo.Method);
        Assert.Equal("0", echo.Header("Content-Length"));
        Assert.Equal("", echo.Body);
    }

    [Fact]
    public async Task SendsALargeBodyWithoutWaitingFor100Continue()
    {
        var body = new string('x', 4096);
        using var response = await SendAsync(HttpMethod.Post, LocalServerRoutes.Echo, NoHeaders, Encoding.UTF8.GetBytes(body), "text/plain");
        var echo = await LocalServerEcho.ReadAsync(response.Body);
        Assert.Null(echo.Header("Expect"));
        Assert.Equal(body, echo.Body);
    }

    [Theory]
    [InlineData("/echo?showCloseButton=false")]
    [InlineData("/echo/PDV-1_a.b~c:d@e!f$g&h'i(j)k*l+m,n;o=p")]
    [InlineData("/echo/Mesa%2012%2FA")]
    [InlineData("/echo/Balc%C3%A3o")]
    public async Task SendsThePathAndQueryExactlyAsGiven(string target)
    {
        using var response = await SendAsync(HttpMethod.Get, target);
        Assert.Equal(target, (await LocalServerEcho.ReadAsync(response.Body)).Target);
    }

    [Fact]
    public async Task OpensANewConnectionForEveryRequestAndAsksToCloseIt()
    {
        using var first = await SendAsync(HttpMethod.Get, LocalServerRoutes.Echo);
        var firstEcho = await LocalServerEcho.ReadAsync(first.Body);
        using var second = await SendAsync(HttpMethod.Get, LocalServerRoutes.Echo);
        var secondEcho = await LocalServerEcho.ReadAsync(second.Body);
        Assert.NotEqual(firstEcho.RemotePort, secondEcho.RemotePort);
        Assert.Equal("close", firstEcho.Header("Connection"), ignoreCase: true);
    }

    [Fact]
    public async Task NeverFollowsARedirect()
    {
        using var response = await SendAsync(HttpMethod.Post, LocalServerRoutes.Redirect, NoHeaders, [1], "application/json");
        Assert.Equal(307, response.StatusCode);
        Assert.Equal("redirect", await ReadTextAsync(response.Body));
        Assert.Equal(1, _server.RequestCount);
    }

    [Fact]
    public async Task ReturnsAnErrorStatusWithItsBody()
    {
        using var response = await SendAsync(HttpMethod.Get, LocalServerRoutes.Busy);
        Assert.Equal(503, response.StatusCode);
        Assert.Equal("{\"code\":503,\"message\":\"busy\"}", await ReadTextAsync(response.Body));
    }

    [Fact]
    public async Task ThrowsTefIPTransportExceptionWhenTheServerCannotBeReached()
    {
        var request = new TransportRequest(HttpMethod.Get, new Uri($"http://127.0.0.1:{LocalServer.FreePort()}/"), NoHeaders);
        await Assert.ThrowsAsync<TefIPTransportException>(() => new HttpTransport().SendAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task ThrowsTefIPTransportExceptionWhenTheConnectionClosesWithoutAResponse()
    {
        await Assert.ThrowsAsync<TefIPTransportException>(() => SendAsync(HttpMethod.Post, LocalServerRoutes.Close));
    }

    [Fact]
    public async Task ThrowsTefIPTransportExceptionWhenTheBodyIsCutShort()
    {
        using var response = await SendAsync(HttpMethod.Post, LocalServerRoutes.Drop);
        await Assert.ThrowsAsync<TefIPTransportException>(() => ReadTextAsync(response.Body));
    }

    [Fact]
    public async Task StopsWaitingForTheHeadersWhenCancelled()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var request = RequestTo(HttpMethod.Get, LocalServerRoutes.Hang);
        var watch = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new HttpTransport().SendAsync(request, cancellation.Token));
        Assert.True(watch.Elapsed < LocalServerRoutes.HangDelay);
    }

    [Fact]
    public async Task DeliversTheFirstChunkOfAStreamBeforeTheResponseEnds()
    {
        using var response = await SendAsync(HttpMethod.Get, LocalServerRoutes.Stream);
        var watch = Stopwatch.StartNew();
        var buffer = new byte[16];
        var count = await response.Body.ReadAsync(buffer, 0, buffer.Length);
        Assert.Equal("a\n", Encoding.UTF8.GetString(buffer, 0, count));
        Assert.True(watch.Elapsed < LocalServerRoutes.StreamPause);
    }

    [Fact]
    public async Task StopsReadingTheBodyWhenTheReadIsCancelled()
    {
        using var response = await SendAsync(HttpMethod.Get, LocalServerRoutes.Stream);
        var buffer = new byte[16];
        Assert.True(await response.Body.ReadAsync(buffer, 0, buffer.Length) > 0);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var watch = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => response.Body.ReadAsync(buffer, 0, buffer.Length, cancellation.Token));
        Assert.True(watch.Elapsed < LocalServerRoutes.StreamPause);
    }

    [Fact]
    public void CreatesAClientWithoutTimeoutRedirectsOrConnectionLimit()
    {
        using var handler = HttpTransport.CreateHandler(null);
        using var client = HttpTransport.CreateClient(handler);
        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
        Assert.Equal(int.MaxValue, handler.MaxConnectionsPerServer);
        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
    }

    [Fact]
    public void KeepsRedirectsOffWhenTheCallerConfiguresTheHandler()
    {
        using var handler = HttpTransport.CreateHandler(configured => configured.AllowAutoRedirect = true);
        Assert.False(handler.AllowAutoRedirect);
    }

    private static async Task<string> ReadTextAsync(Stream body)
    {
        using var reader = new StreamReader(body);
        return await reader.ReadToEndAsync();
    }

    private TransportRequest RequestTo(HttpMethod method, string target, IReadOnlyDictionary<string, string>? headers = null, byte[]? body = null, string? contentType = null) =>
        new(method, new Uri(_server.Url + target), headers ?? NoHeaders, body is null ? (ReadOnlyMemory<byte>?)null : body, contentType);

    private Task<TransportResponse> SendAsync(HttpMethod method, string target, IReadOnlyDictionary<string, string>? headers = null, byte[]? body = null, string? contentType = null) =>
        new HttpTransport().SendAsync(RequestTo(method, target, headers, body, contentType), CancellationToken.None);
}
