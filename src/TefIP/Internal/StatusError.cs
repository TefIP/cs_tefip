using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TefIP.Internal;

internal static class StatusError
{
    private const int RequestTimeout = 408;
    private const int TerminalBusy = 503;
    private const int FirstServerError = 500;
    private const int LongestTextMessage = 200;

    internal static TefIPRequestException From(int status, byte[] body, bool movesMoney)
    {
        var text = Encoding.UTF8.GetString(body);
        using var document = TryParse(text);
        var root = document?.RootElement;
        var outcomeUnknown = movesMoney && MayHaveRun(status, root);
        return new TefIPRequestException(MessageOf(status, text, root), status, text, outcomeUnknown);
    }

    private static bool MayHaveRun(int status, JsonElement? root)
    {
        if (status == TerminalBusy)
        {
            return !IsTerminalBusy(root);
        }

        return status == RequestTimeout || status >= FirstServerError;
    }

    private static bool IsTerminalBusy(JsonElement? root)
    {
        if (root is not { ValueKind: JsonValueKind.Object } body)
        {
            return false;
        }

        var hasBusyCode = body.TryGetProperty("code", out var code)
            && code.ValueKind == JsonValueKind.Number
            && code.TryGetInt32(out var number)
            && number == TerminalBusy;
        return hasBusyCode && body.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String;
    }

    private static string MessageOf(int status, string text, JsonElement? root)
    {
        var fallback = "HTTP " + status.ToString(CultureInfo.InvariantCulture);
        if (root is { ValueKind: JsonValueKind.Object } json
            && json.TryGetProperty("message", out var message)
            && message.ValueKind == JsonValueKind.String)
        {
            return message.GetString() ?? fallback;
        }

        if (root is not null)
        {
            return fallback;
        }

        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return fallback;
        }

        return trimmed.Length > LongestTextMessage ? trimmed.Substring(0, LongestTextMessage) : trimmed;
    }

    private static JsonDocument? TryParse(string text)
    {
        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
