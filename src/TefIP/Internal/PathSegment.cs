using System;

namespace TefIP.Internal;

internal static class PathSegment
{
    private const string PlainPunctuation = "-._~!$&'()*+,;=:@";
    private const string SaleClearRoute = "clear";

    internal static string Plain(string? value, string field)
    {
        if (value is null || IsDotSegment(value) || !IsPlain(value))
        {
            throw new TefIPValidationException($"{field} must be non-empty, without spaces, accents, / ? # or %");
        }

        return value;
    }

    internal static string Encoded(string? value, string field)
    {
        if (value is null || IsDotSegment(value) || value.Length == 0)
        {
            throw new TefIPValidationException($"{field} must be non-empty and not \".\" or \"..\"");
        }

        return Uri.EscapeDataString(value);
    }

    internal static string SaleEntryId(string? id)
    {
        if (string.Equals(id, SaleClearRoute, StringComparison.Ordinal))
        {
            throw new TefIPValidationException("id must not be \"clear\", the terminal reads it as the clear route");
        }

        return Plain(id, "id");
    }

    private static bool IsDotSegment(string value) => value is "." or "..";

    private static bool IsPlain(string value) => value.Length > 0 && Ascii.AllLetterDigitOr(value, PlainPunctuation);
}
