using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>How a question or form behaves. Unset fields take the terminal defaults.</summary>
public sealed record AskParameters
{
    public string? ButtonText { get; init; }

    public bool? ShowCancelButton { get; init; }

    public string? ButtonCancelText { get; init; }

    public bool? ShowSuccessMessage { get; init; }

    public string? SuccessMessage { get; init; }

    /// <summary>How long the success message stays, in milliseconds.</summary>
    public int? SuccessMessageInterval { get; init; }

    /// <summary>Asks the operator to confirm before sending the answer.</summary>
    public bool? ConfirmAnswer { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject("parameters");
        writer.WriteOptional("buttonText", ButtonText);
        writer.WriteOptional("showCancelButton", ShowCancelButton);
        writer.WriteOptional("buttonCancelText", ButtonCancelText);
        writer.WriteOptional("showSuccessMessage", ShowSuccessMessage);
        writer.WriteOptional("successMessage", SuccessMessage);
        writer.WriteOptional("successMessageInterval", SuccessMessageInterval);
        writer.WriteOptional("confirmAnswer", ConfirmAnswer);
        writer.WriteEndObject();
    }
}
