using System;

namespace TefIP;

/// <summary>Base of every exception the SDK throws on purpose.</summary>
public abstract class TefIPException : Exception
{
    private protected TefIPException(string message, bool outcomeUnknown = false, Exception? innerException = null)
        : base(message, innerException)
    {
        OutcomeUnknown = outcomeUnknown;
    }

    /// <summary>
    /// <see langword="true"/> when a charge or reversal may have run on the terminal. Never charge again: read the
    /// transaction back by its reference id first. Always <see langword="false"/> for any other call.
    /// </summary>
    public bool OutcomeUnknown { get; }
}
