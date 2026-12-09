using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>The result screen shown when the sale is finalized or canceled. Unset fields take the terminal defaults.</summary>
public sealed record SaleClosingOptions
{
    public string? Message { get; init; }

    public bool? ShowMessage { get; init; }

    public bool? ShowCloseButton { get; init; }

    /// <summary>When <see langword="false"/>, no result screen opens.</summary>
    public bool? ShowResultScreen { get; init; }

    public string? ButtonCloseText { get; init; }

    /// <summary>Milliseconds before the screen closes by itself; 0 keeps it open.</summary>
    public int? MessageInterval { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteOptional("message", Message);
        writer.WriteOptional("showMessage", ShowMessage);
        writer.WriteOptional("showCloseButton", ShowCloseButton);
        writer.WriteOptional("showResultScreen", ShowResultScreen);
        writer.WriteOptional("buttonCloseText", ButtonCloseText);
        writer.WriteOptional("messageInterval", MessageInterval);
    }
}
