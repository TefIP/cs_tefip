using System;

namespace TefIP.Transport;

/// <summary>
/// Thrown by an <see cref="ITefIPTransport"/> when the request could not be exchanged. The SDK copies its
/// message into the <see cref="TefIPRequestException"/> it throws, so the message must not hold credentials.
/// </summary>
public sealed class TefIPTransportException : Exception
{
    public TefIPTransportException(string message)
        : base(message)
    {
    }

    public TefIPTransportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
