using System.Globalization;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>How a printed or displayed text looks. Unset fields take the terminal defaults.</summary>
public sealed record TextStyle
{
    public bool? Bold { get; init; }

    public bool? Italic { get; init; }

    /// <summary>The font size in pixels, for example 12 or 18.</summary>
    public int? FontSize { get; init; }

    public string? FontName { get; init; }

    public TextAlignment? Alignment { get; init; }

    /// <summary>Swaps the text and background colors.</summary>
    public bool? Reverse { get; init; }

    internal static void WriteOptional(Utf8JsonWriter writer, TextStyle? style)
    {
        if (style is not null)
        {
            writer.WriteObject("customization", style.Write);
        }
    }

    private void Write(Utf8JsonWriter writer)
    {
        if (Bold is not null || Italic is not null)
        {
            writer.WriteObject("font_style", fontStyle =>
            {
                fontStyle.WriteOptional("bold", Bold);
                fontStyle.WriteOptional("italic", Italic);
            });
        }

        writer.WriteOptional("font_name", FontName);
        writer.WriteOptional("font_size", FontSize);
        if (Alignment is { } alignment)
        {
            writer.WriteNumber("alignment", int.Parse(Wire.TextAlignments.Wire(alignment, "alignment"), CultureInfo.InvariantCulture));
        }

        writer.WriteOptional("reverse", Reverse);
    }
}
