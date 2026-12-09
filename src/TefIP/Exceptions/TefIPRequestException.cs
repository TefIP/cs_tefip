using System;

namespace TefIP;

/// <summary>The terminal answered with an error status, or the exchange failed.</summary>
public sealed class TefIPRequestException : TefIPException
{
    /// <summary>The <see cref="StatusCode"/> of an exchange that never got a status from the terminal.</summary>
    public const int Unreachable = -1;

    internal TefIPRequestException(string message, int statusCode, string? responseBody, bool outcomeUnknown, Exception? innerException = null)
        : base(message, outcomeUnknown, innerException)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    /// <summary>The HTTP status, or <see cref="Unreachable"/> when the exchange failed before or during the response.</summary>
    public int StatusCode { get; }

    /// <summary>The error body the terminal sent. It may hold the terminal's own text: review it before logging.</summary>
    public string? ResponseBody { get; }
}
