using System.Collections.Generic;

namespace TefIP.Internal;

internal static class CallerName
{
    internal const string HeaderName = "X-Caller-Name";
    private const int MaxLength = 64;
    private const string Punctuation = " ._-";

    internal static IReadOnlyDictionary<string, string> Header(string? callerName)
    {
        if (callerName is null)
        {
            return new Dictionary<string, string>();
        }

        if (!IsValid(callerName))
        {
            throw new TefIPValidationException("callerName must be 1 to 64 characters of A-Z a-z 0-9 space . _ -");
        }

        return new Dictionary<string, string> { [HeaderName] = callerName };
    }

    private static bool IsValid(string callerName) =>
        callerName.Length is > 0 and <= MaxLength && Ascii.AllLetterDigitOr(callerName, Punctuation);
}
