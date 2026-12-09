using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;

namespace TefIP.Transport;

/// <summary>One HTTP request to the terminal. <see cref="ToString"/> and the debugger show header names only.</summary>
[DebuggerDisplay("{ToString(),nq}")]
[DebuggerTypeProxy(typeof(TransportRequestView))]
public sealed class TransportRequest
{
    public TransportRequest(
        HttpMethod method,
        Uri url,
        IReadOnlyDictionary<string, string> headers,
        ReadOnlyMemory<byte>? content = null,
        string? contentType = null)
    {
        Method = method ?? throw new ArgumentNullException(nameof(method));
        Url = url ?? throw new ArgumentNullException(nameof(url));
        Headers = headers ?? throw new ArgumentNullException(nameof(headers));
        Content = content;
        ContentType = contentType;
    }

    public HttpMethod Method { get; }

    public Uri Url { get; }

    /// <summary>Request headers, the <c>Authorization</c> header included. Never log their values.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    public ReadOnlyMemory<byte>? Content { get; }

    public string? ContentType { get; }

    public override string ToString() => $"{Method} {Url}";

    private sealed class TransportRequestView(TransportRequest request)
    {
        public HttpMethod Method => request.Method;

        public Uri Url => request.Url;

        public string[] HeaderNames => request.Headers.Keys.ToArray();

        public int? ContentLength => request.Content?.Length;

        public string? ContentType => request.ContentType;
    }
}
