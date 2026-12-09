using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Transport;

namespace TefIP.Internal;

[DebuggerDisplay("{ToString(),nq}")]
internal sealed class Requester(string baseUrl, IReadOnlyDictionary<string, string> headers, TimeSpan? timeout, ITefIPTransport transport)
{
    private const int BufferSize = 8192;
    private const int FirstSuccess = 200;
    private const int FirstNonSuccess = 300;

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly IReadOnlyDictionary<string, string> _headers = headers;

    internal string BaseUrl { get; } = baseUrl;

    public override string ToString() => BaseUrl;

    internal async Task<T> JsonAsync<T>(Call call, Func<JsonElement, T> read, TimeSpan? callTimeout, CancellationToken cancellationToken)
    {
        var body = await BytesAsync(call, callTimeout, cancellationToken).ConfigureAwait(false);
        try
        {
            using var document = JsonDocument.Parse(body);
            return read(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or ResponseShapeException or ArgumentOutOfRangeException)
        {
            throw new TefIPUnexpectedResponseException(exception.Message, call.MovesMoney, exception);
        }
    }

    internal async Task<byte[]> BytesAsync(Call call, TimeSpan? callTimeout, CancellationToken cancellationToken)
    {
        var limit = LimitOf(call, callTimeout);
        cancellationToken.ThrowIfCancellationRequested();
        using var timer = Timer(limit);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);
        using var response = await OpenAsync(call, limit, timer, linked.Token, cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadAllAsync(response.Body, linked.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            throw Unreachable(exception, call, limit, timer, cancellationToken);
        }
    }

    internal async IAsyncEnumerable<string> LinesAsync(Call call, TimeSpan? callTimeout, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var limit = LimitOf(call, callTimeout);
        cancellationToken.ThrowIfCancellationRequested();
        using var response = await OpenStreamAsync(call, limit, cancellationToken).ConfigureAwait(false);
        var splitter = new LineSplitter();
        var buffer = new byte[BufferSize];
        while (await ReadChunkAsync(response.Body, buffer, call, cancellationToken).ConfigureAwait(false) is var count && count > 0)
        {
            foreach (var line in splitter.Push(buffer, count))
            {
                yield return line;
            }
        }

        foreach (var line in splitter.Finish())
        {
            yield return line;
        }
    }

    private async Task<TransportResponse> OpenStreamAsync(Call call, TimeSpan? limit, CancellationToken cancellationToken)
    {
        using var timer = Timer(limit);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);
        try
        {
            return await OpenAsync(call, limit, timer, linked.Token, cancellationToken).ConfigureAwait(false);
        }
        catch (TefIPRequestException exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException("The log stream was cancelled", exception, cancellationToken);
        }
    }

    private static async Task<int> ReadChunkAsync(Stream body, byte[] buffer, Call call, CancellationToken cancellationToken)
    {
        try
        {
            return await body.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw Unreachable(exception, call, null, null, cancellationToken);
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every transport failure becomes a TefIPRequestException.")]
    [SuppressMessage("Reliability", "CA2000", Justification = "The response is returned to the caller, or disposed before the error is thrown.")]
    private async Task<TransportResponse> OpenAsync(Call call, TimeSpan? limit, CancellationTokenSource timer, CancellationToken linkedToken, CancellationToken cancellationToken)
    {
        TransportResponse response;
        try
        {
            response = await transport.SendAsync(ToTransportRequest(call), linkedToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            throw Unreachable(exception, call, limit, timer, cancellationToken);
        }

        if (response.StatusCode is >= FirstSuccess and < FirstNonSuccess)
        {
            return response;
        }

        using (response)
        {
            var body = await ReadErrorBodyAsync(response.Body, linkedToken).ConfigureAwait(false);
            throw StatusError.From(response.StatusCode, body, call.MovesMoney);
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "An error body that cannot be read leaves the status as the only information.")]
    private static async Task<byte[]> ReadErrorBodyAsync(Stream body, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadAllAsync(body, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return [];
        }
    }

    private static async Task<byte[]> ReadAllAsync(Stream body, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        var buffer = new byte[BufferSize];
        int count;
        while ((count = await body.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await copy.WriteAsync(buffer, 0, count, cancellationToken).ConfigureAwait(false);
        }

        return copy.ToArray();
    }

    private TimeSpan? LimitOf(Call call, TimeSpan? callTimeout)
    {
        TimeLimit.Check(callTimeout, "timeout");
        return callTimeout ?? (call.Kind == CallKind.Query ? timeout : null);
    }

    private static CancellationTokenSource Timer(TimeSpan? limit)
    {
        var timer = new CancellationTokenSource();
        if (limit is { } value)
        {
            timer.CancelAfter(value);
        }

        return timer;
    }

    private static TefIPRequestException Unreachable(Exception exception, Call call, TimeSpan? limit, CancellationTokenSource? timer, CancellationToken cancellationToken)
    {
        var movesMoney = call.MovesMoney;
        if (cancellationToken.IsCancellationRequested)
        {
            var cancelled = exception as OperationCanceledException ?? new OperationCanceledException(cancellationToken);
            return new TefIPRequestException("The request was cancelled", TefIPRequestException.Unreachable, null, movesMoney, cancelled);
        }

        if (timer is { IsCancellationRequested: true } && limit is { } expired)
        {
            var message = "The request timed out after " + TimeLimit.Describe(expired) + " seconds";
            return new TefIPRequestException(message, TefIPRequestException.Unreachable, null, movesMoney, exception as OperationCanceledException);
        }

        return exception is TefIPTransportException transportFailure
            ? new TefIPRequestException(transportFailure.Message, TefIPRequestException.Unreachable, null, movesMoney, transportFailure)
            : new TefIPRequestException("The transport failed with " + exception.GetType().Name, TefIPRequestException.Unreachable, null, movesMoney);
    }

    private TransportRequest ToTransportRequest(Call call)
    {
        var requestHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in _headers)
        {
            requestHeaders[header.Key] = header.Value;
        }

        foreach (var header in call.Headers)
        {
            requestHeaders[header.Key] = header.Value;
        }

        var url = new Uri(BaseUrl + call.Path + call.Query);
        var content = call.Content is { } bytes ? new ReadOnlyMemory<byte>(bytes) : (ReadOnlyMemory<byte>?)null;
        return new TransportRequest(call.Method, url, requestHeaders, content, call.ContentType);
    }
}
