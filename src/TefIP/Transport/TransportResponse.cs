using System;
using System.IO;

namespace TefIP.Transport;

/// <summary>The status and the body stream of one HTTP response. Disposing it releases the connection.</summary>
public sealed class TransportResponse : IDisposable
{
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="body">The body, read as it arrives. Disposed with the response.</param>
    public TransportResponse(int statusCode, Stream body)
    {
        StatusCode = statusCode;
        Body = body ?? throw new ArgumentNullException(nameof(body));
    }

    public int StatusCode { get; }

    public Stream Body { get; }

    public void Dispose() => Body.Dispose();
}
