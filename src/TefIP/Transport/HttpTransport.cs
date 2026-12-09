using System;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Transport;

/// <summary>
/// Sends each request on a new connection through <see cref="HttpClient"/>, closes it after the response and never
/// follows a redirect. <paramref name="configureHandler"/> may set TLS options (for example a certificate
/// validation callback for a private certificate authority); redirects stay off whatever it sets.
/// </summary>
public sealed class HttpTransport(Action<HttpClientHandler>? configureHandler = null) : ITefIPTransport
{
    [SuppressMessage("Reliability", "CA2000", Justification = "The client and the response belong to the returned body stream, or are disposed on failure.")]
    public async Task<TransportResponse> SendAsync(TransportRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var client = CreateClient(CreateHandler(configureHandler));
        try
        {
            using var message = ToMessage(request);
            var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
#if NET
            var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
#else
            var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
#endif
            return new TransportResponse((int)response.StatusCode, new HttpBodyStream(body, response, client));
        }
        catch (Exception exception)
        {
            client.Dispose();
            throw Translate(exception, cancellationToken);
        }
    }

    internal static HttpClientHandler CreateHandler(Action<HttpClientHandler>? configureHandler)
    {
        var handler = new HttpClientHandler { UseCookies = false, MaxConnectionsPerServer = int.MaxValue };
        configureHandler?.Invoke(handler);
        handler.AllowAutoRedirect = false;
        return handler;
    }

    internal static HttpClient CreateClient(HttpClientHandler handler) =>
        new(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };

    private static Exception Translate(Exception exception, CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            return new TefIPTransportException("The request to the terminal failed: " + exception.Message, exception);
        }

        return exception as OperationCanceledException ?? new OperationCanceledException("The request was cancelled", exception, cancellationToken);
    }

    private static HttpRequestMessage ToMessage(TransportRequest request)
    {
        var message = new HttpRequestMessage(request.Method, request.Url) { Content = ContentOf(request) };
        foreach (var header in request.Headers)
        {
            message.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        message.Headers.ExpectContinue = false;
        message.Headers.ConnectionClose = true;
        return message;
    }

    private static ByteArrayContent? ContentOf(TransportRequest request)
    {
        if (request.Content is not { } content)
        {
            return IsGet(request.Method) ? null : new ByteArrayContent([]);
        }

        var body = new ByteArrayContent(content.ToArray());
        if (request.ContentType is not null)
        {
            body.Headers.ContentType = new MediaTypeHeaderValue(request.ContentType);
        }

        return body;
    }

    private static bool IsGet(HttpMethod method) => string.Equals(method.Method, HttpMethod.Get.Method, StringComparison.OrdinalIgnoreCase);
}
