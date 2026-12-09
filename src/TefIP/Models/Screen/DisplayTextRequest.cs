using System.Collections.Generic;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <param name="Content">The lines shown full screen.</param>
public sealed record DisplayTextRequest(IReadOnlyList<TextLine> Content)
{
    /// <summary>A color name (for example <c>white</c>) or <c>#RRGGBB</c> / <c>#AARRGGBB</c>.</summary>
    public string? BackgroundColor { get; init; }

    public bool? ShowCloseButton { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WritePropertyName("content");
        TextLine.WriteAll(writer, Content);
        writer.WriteOptional("backgroundColor", BackgroundColor);
        writer.WriteOptional("showCloseButton", ShowCloseButton);
    }
}
