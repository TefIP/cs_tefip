using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <param name="Image">
/// An http(s) URL (the terminal downloads it: up to 20 MiB, 15 seconds and 8192 x 8192 pixels) or a base64 image.
/// </param>
public sealed record DisplayImageRequest(string Image)
{
    public bool? ShowCloseButton { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        if (string.IsNullOrEmpty(Image))
        {
            throw new TefIPValidationException("image must be a URL or a base64 image");
        }

        writer.WriteString("image", Image);
        writer.WriteOptional("showCloseButton", ShowCloseButton);
    }
}
