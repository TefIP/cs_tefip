using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <param name="Value">Accepted by the terminal but not returned: the answer carries the option's id.</param>
public sealed record AskOption(long Id, string Name, string? Value = null)
{
    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteNumber("id", Id);
        writer.WriteString("name", Name);
        writer.WriteOptional("value", Value);
        writer.WriteEndObject();
    }
}
