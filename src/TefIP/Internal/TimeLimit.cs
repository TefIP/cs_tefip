using System;
using System.Globalization;

namespace TefIP.Internal;

internal static class TimeLimit
{
    private static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(int.MaxValue);

    internal static TimeSpan? Check(TimeSpan? value, string field)
    {
        if (value is not { } limit || (limit > TimeSpan.Zero && limit <= Longest))
        {
            return value;
        }

        throw new TefIPValidationException($"{field} must be positive and at most {int.MaxValue} milliseconds");
    }

    internal static string Describe(TimeSpan limit) => limit.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
}
