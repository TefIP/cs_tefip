using System;
using System.Globalization;
using TefIP.Internal;

namespace TefIP;

/// <summary>Filters for reading or downloading the terminal logs. Unset fields do not filter.</summary>
public sealed record LogFilter
{
    private readonly int? _limit;

    public LogLevel? Level { get; init; }

    public LogSource? Source { get; init; }

    public DateTimeOffset? DateFrom { get; init; }

    public DateTimeOffset? DateTo { get; init; }

    /// <summary>The most entries to return, 1 or more.</summary>
    public int? Limit
    {
        get => _limit;
        init => _limit = value is null or >= 1 ? value : throw new TefIPValidationException("limit must be 1 or more");
    }

    internal (string Name, string? Value)[] Query() =>
    [
        ("level", Level is { } level ? Wire.LogLevels.Wire(level, "level") : null),
        ("source", Source is { } source ? Wire.LogSources.Wire(source, "source") : null),
        ("dateFrom", Utc(DateFrom)),
        ("dateTo", Utc(DateTo)),
        ("limit", Limit?.ToString(CultureInfo.InvariantCulture)),
    ];

    private static string? Utc(DateTimeOffset? date) =>
        date?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
}
