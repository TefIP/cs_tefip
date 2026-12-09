using System;
using TefIP.Internal;

namespace TefIP;

public sealed record LogEntry(long Id, LogLevel Level, LogSource Source, string Message, string? Details, DateTimeOffset CreatedAt)
{
    internal static LogEntry Read(JsonFields json) =>
        new(
            json.Integer("id"),
            json.Enum("level", Wire.LogLevels),
            json.Enum("source", Wire.LogSources),
            json.Text("message"),
            json.OptionalText("details"),
            json.UnixTime("createdAt"));
}
