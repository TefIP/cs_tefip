using System;
using System.Collections.Generic;
using System.Text;

namespace TefIP.Internal;

internal static class RequestHeaders
{
    private const string TokenPunctuation = "!#$%&'*+-.^_`|~";
    private static readonly string[] Reserved = ["Host", "Content-Type", "Content-Length", "Connection", "Transfer-Encoding", "Expect", CallerName.HeaderName];

    internal static IReadOnlyDictionary<string, string> Build(string? username, string? password, IReadOnlyDictionary<string, string>? headers)
    {
        var built = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in headers ?? new Dictionary<string, string>())
        {
            Check(header.Key, header.Value);
            built[header.Key] = header.Value;
        }

        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            built["Authorization"] = Basic(username!, password!);
        }

        return built;
    }

    private static string Basic(string username, string password)
    {
        if (Ascii.Contains(username, ':'))
        {
            throw new TefIPValidationException("username must not contain \":\"");
        }

        return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(username + ":" + password));
    }

    private static void Check(string name, string value)
    {
        var allowed = IsToken(name) && IsPlainValue(value) && Array.FindIndex(Reserved, reserved => string.Equals(reserved, name, StringComparison.OrdinalIgnoreCase)) < 0;
        if (!allowed)
        {
            throw new TefIPValidationException("headers must have token names, printable ASCII values and leave out Host, Content-Type, Content-Length, Connection, Transfer-Encoding, Expect and X-Caller-Name");
        }
    }

    private static bool IsToken(string name) => !string.IsNullOrEmpty(name) && Ascii.AllLetterDigitOr(name, TokenPunctuation);

    private static bool IsPlainValue(string? value)
    {
        if (value is null)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (character is not ('\t' or (>= ' ' and <= '~')))
            {
                return false;
            }
        }

        return true;
    }
}
