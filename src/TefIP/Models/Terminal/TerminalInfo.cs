using TefIP.Internal;

namespace TefIP;

/// <param name="IsActive">Whether the app is in the foreground.</param>
/// <param name="IsBusy">Whether an exclusive operation (payment, print, configuration) is running.</param>
public sealed record TerminalInfo(
    string AppName,
    string Version,
    string Build,
    string Platform,
    string Locale,
    string TimeZone,
    string Mode,
    bool IsActive,
    bool IsBusy)
{
    internal static TerminalInfo Read(JsonFields json) =>
        new(
            json.Text("appName"),
            json.Text("version"),
            json.Text("build"),
            json.Text("platform"),
            json.Text("locale"),
            json.Text("timeZone"),
            json.Text("mode"),
            json.Flag("isActive"),
            json.Flag("isBusy"));
}
