using System.Collections.Generic;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>One question for the operator. Unset fields take the terminal defaults.</summary>
public sealed record AskQuestion
{
    public long? Id { get; init; }

    /// <summary>The text shown. Without it the terminal shows the label of <see cref="Type"/>.</summary>
    public string? Question { get; init; }

    /// <summary>The input and its validation. Without it the terminal asks for text.</summary>
    public QuestionType? Type { get; init; }

    public bool? Required { get; init; }

    public int? MinLength { get; init; }

    public int? MaxLength { get; init; }

    public string? DefaultValue { get; init; }

    public string? Mask { get; init; }

    /// <summary>The pattern of a <see cref="QuestionType.Regex"/> question.</summary>
    public string? Regex { get; init; }

    public string? ErrorMessage { get; init; }

    /// <summary>The choices of a <see cref="QuestionType.List"/> or <see cref="QuestionType.Button"/> question.</summary>
    public IReadOnlyList<AskOption>? Options { get; init; }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteOptional("id", Id);
        writer.WriteOptional("question", Question);
        writer.WriteOptional("type", Type is { } type ? Wire.QuestionTypes.Wire(type, "type") : null);
        writer.WriteOptional("required", Required);
        writer.WriteOptional("minLength", MinLength);
        writer.WriteOptional("maxLength", MaxLength);
        writer.WriteOptional("defaultValue", DefaultValue);
        writer.WriteOptional("mask", Mask);
        writer.WriteOptional("regex", Regex);
        writer.WriteOptional("errorMessage", ErrorMessage);
        if (Options is { } options)
        {
            writer.WriteList("options", options, static (itemWriter, option) => option.Write(itemWriter));
        }

        writer.WriteEndObject();
    }
}
