using System;

namespace TefIP;

/// <summary>The terminal answered with success, but the body could not be read: not JSON, a missing field, a wrong type or an unknown enum value.</summary>
public sealed class TefIPUnexpectedResponseException : TefIPException
{
    internal TefIPUnexpectedResponseException(string message, bool outcomeUnknown, Exception? innerException = null)
        : base("Unexpected response from the terminal: " + message, outcomeUnknown, innerException)
    {
    }
}
