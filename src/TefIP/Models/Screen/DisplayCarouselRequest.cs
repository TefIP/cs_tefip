using System.Collections.Generic;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <param name="Images">Each item is an http(s) URL or a base64 PNG or JPG. At least one.</param>
public sealed record DisplayCarouselRequest(IReadOnlyList<string> Images)
{
    /// <summary>Milliseconds between images.</summary>
    public int? IntervalMs { get; init; }

    public CarouselTransition? Transition { get; init; }

    /// <summary>A color name (for example <c>white</c>) or <c>#RRGGBB</c> / <c>#AARRGGBB</c>.</summary>
    public string? BackgroundColor { get; init; }

    public bool? ShowCloseButton { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        if (Images is null || Images.Count == 0)
        {
            throw new TefIPValidationException("images must have at least one image");
        }

        writer.WriteList("images", Images, static (itemWriter, image) => itemWriter.WriteStringValue(image));
        writer.WriteOptional("intervalMs", IntervalMs);
        writer.WriteOptional("transition", Transition is { } transition ? Wire.CarouselTransitions.Wire(transition, "transition") : null);
        writer.WriteOptional("backgroundColor", BackgroundColor);
        writer.WriteOptional("showCloseButton", ShowCloseButton);
    }
}
