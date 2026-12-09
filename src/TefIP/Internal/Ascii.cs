namespace TefIP.Internal;

internal static class Ascii
{
    internal static bool IsLetterOrDigit(char character) =>
        character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9');

    internal static bool Contains(string text, char character)
    {
        foreach (var candidate in text)
        {
            if (candidate == character)
            {
                return true;
            }
        }

        return false;
    }

    internal static bool AllLetterDigitOr(string text, string punctuation)
    {
        foreach (var character in text)
        {
            if (!IsLetterOrDigit(character) && !Contains(punctuation, character))
            {
                return false;
            }
        }

        return true;
    }
}
