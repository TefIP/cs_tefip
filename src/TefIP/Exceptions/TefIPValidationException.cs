namespace TefIP;

/// <summary>The request was refused before sending. The message names the field and the expected shape.</summary>
public sealed class TefIPValidationException : TefIPException
{
    internal TefIPValidationException(string message)
        : base(message)
    {
    }
}
