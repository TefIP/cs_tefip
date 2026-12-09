using TefIP.Internal;

namespace TefIP;

public sealed record TerminalStatus(string Status, long UptimeSeconds, string StartedAt)
{
    internal static TerminalStatus Read(JsonFields json) =>
        new(json.Text("status"), json.Integer("uptimeSeconds"), json.Text("startedAt"));
}
