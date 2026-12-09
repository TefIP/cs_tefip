using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Transport;

namespace TefIP.Testing.Fakes;

public sealed class FakeTransport : ITefIPTransport
{
    private readonly Queue<Func<CancellationToken, Task<TransportResponse>>> _replies = new();
    private readonly List<TransportRequest> _requests = [];

    public IReadOnlyList<TransportRequest> Requests => _requests;

    public TransportRequest Last => _requests.Count > 0
        ? _requests[_requests.Count - 1]
        : throw new InvalidOperationException("FakeTransport received no request");

    public string? LastBody => Last.Content is { } content ? Encoding.UTF8.GetString(content.ToArray()) : null;

    public string LastTarget => Last.Url.PathAndQuery;

    public ChunkedStream? LastBodyStream { get; private set; }

    public FakeTransport ReplyJson(string json, int status = 200) => ReplyChunks([json], status);

    public FakeTransport ReplyText(string text, int status = 200) => ReplyChunks([text], status);

    public FakeTransport ReplyChunks(IEnumerable<string> chunks, int status = 200) =>
        Reply(_ => Task.FromResult(Respond(status, ChunkedStream.OfText(chunks))));

    public FakeTransport ReplyBytes(IEnumerable<byte[]> chunks, int status = 200) =>
        Reply(_ => Task.FromResult(Respond(status, new ChunkedStream(chunks))));

    public FakeTransport DropAfter(IEnumerable<string> chunks, Exception failure, int status = 200) =>
        Reply(_ => Task.FromResult(Respond(status, ChunkedStream.OfText(chunks, failure))));

    public FakeTransport HangAfter(IEnumerable<string> chunks, int status = 200) =>
        Reply(_ => Task.FromResult(Respond(status, ChunkedStream.OfText(chunks, hangAtEnd: true))));

    public FakeTransport ReplyJsonAfter(TimeSpan delay, string json, int status = 200) =>
        Reply(async token =>
        {
            await Task.Delay(delay, token);
            return Respond(status, ChunkedStream.OfText([json]));
        });

    public FakeTransport Hang() =>
        Reply(async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("Unreachable");
        });

    public FakeTransport Fail(Exception failure) => Reply(_ => throw failure);

    public Task<TransportResponse> SendAsync(TransportRequest request, CancellationToken cancellationToken)
    {
        _requests.Add(request);
        if (_replies.Count == 0)
        {
            throw new InvalidOperationException($"FakeTransport has no reply for {request}");
        }

        return _replies.Dequeue()(cancellationToken);
    }

    public string? Header(string name) => Last.Headers.TryGetValue(name, out var value) ? value : null;

    private FakeTransport Reply(Func<CancellationToken, Task<TransportResponse>> reply)
    {
        _replies.Enqueue(reply);
        return this;
    }

    private TransportResponse Respond(int status, ChunkedStream body)
    {
        LastBodyStream = body;
        return new TransportResponse(status, body);
    }
}
