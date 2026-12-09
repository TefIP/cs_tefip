using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

public sealed record NotificationRequest(string Title, string Message)
{
    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("title", Title);
        writer.WriteString("message", Message);
    }
}
