using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>One cell of a column line or a table.</summary>
/// <param name="Size">The width of the column as a percentage of the line.</param>
public sealed record TextCell(string Content, int? Size = null, TextStyle? Style = null)
{
    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteObject("row", row =>
        {
            TextStyle.WriteOptional(row, Style);
            row.WriteString("content", Content);
            row.WriteOptional("size", Size);
        });
        writer.WriteEndObject();
    }
}
