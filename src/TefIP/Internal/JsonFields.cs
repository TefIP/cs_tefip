using System;
using System.Collections.Generic;
using System.Text.Json;

namespace TefIP.Internal;

internal readonly struct JsonFields
{
    private readonly JsonElement _element;
    private readonly string _path;

    private JsonFields(JsonElement element, string path)
    {
        _element = element;
        _path = path;
    }

    internal static JsonFields Of(JsonElement element, string path = "response")
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new ResponseShapeException($"{path} must be a JSON object");
        }

        return new JsonFields(element, path);
    }

    internal static IReadOnlyList<T> ListOf<T>(JsonElement element, Func<JsonFields, T> read, string path = "response")
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            throw new ResponseShapeException($"{path} must be a JSON array");
        }

        var items = new List<T>();
        foreach (var item in element.EnumerateArray())
        {
            items.Add(read(Of(item, path + "[]")));
        }

        return items;
    }

    internal string Text(string name) => NullableText(name) ?? throw Shape(name, "a string");

    internal string? NullableText(string name) => ReadText(Present(name), name);

    internal string? OptionalText(string name) => ReadText(Find(name), name);

    internal long Integer(string name) => ReadInteger(Present(name), name) ?? throw Shape(name, "an integer");

    internal long? OptionalInteger(string name) => ReadInteger(Find(name), name);

    internal int Int32(string name)
    {
        var value = Integer(name);
        return value is >= int.MinValue and <= int.MaxValue ? (int)value : throw Shape(name, "a 32-bit integer");
    }

    internal decimal Number(string name) => ReadNumber(Present(name), name) ?? throw Shape(name, "a number");

    internal decimal? OptionalNumber(string name) => ReadNumber(Find(name), name);

    internal bool Flag(string name) => ReadFlag(Present(name), name) ?? throw Shape(name, "a boolean");

    internal bool? OptionalFlag(string name) => ReadFlag(Find(name), name);

    internal DateTimeOffset UnixTime(string name) => DateTimeOffset.FromUnixTimeSeconds(Integer(name));

    internal DateTimeOffset? OptionalUnixTime(string name) =>
        OptionalInteger(name) is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    internal TEnum Enum<TEnum>(string name, WireValues<TEnum> values)
        where TEnum : struct, Enum =>
        OptionalEnum(name, values) ?? throw Shape(name, "a string");

    internal TEnum? OptionalEnum<TEnum>(string name, WireValues<TEnum> values)
        where TEnum : struct, Enum
    {
        var wire = OptionalText(name);
        if (wire is null)
        {
            return null;
        }

        return values.TryParse(wire, out var value)
            ? value
            : throw new ResponseShapeException($"{Field(name)} has a value the SDK does not know");
    }

    internal JsonFields Object(string name) => Of(Present(name) ?? throw Shape(name, "a JSON object"), Field(name));

    internal JsonFields? OptionalObject(string name) => Find(name) is { } element ? Of(element, Field(name)) : null;

    internal JsonElement? NullableObject(string name) => ReadObject(Present(name), name);

    internal JsonElement? OptionalDetails(string name)
    {
        var element = Find(name);
        if (element is not { ValueKind: JsonValueKind.String } text)
        {
            return ReadObject(element, name);
        }

        return ReadObject(ParseText(text.GetString() ?? "", name), name);
    }

    internal IReadOnlyList<T> List<T>(string name, Func<JsonFields, T> read) =>
        ListOf(Present(name) ?? throw Shape(name, "a JSON array"), read, Field(name));

    internal IReadOnlyList<T>? OptionalList<T>(string name, Func<JsonFields, T> read) =>
        Find(name) is { } element ? ListOf(element, read, Field(name)) : null;

    internal IReadOnlyList<string> Texts(string name)
    {
        var element = Present(name);
        if (element is not { ValueKind: JsonValueKind.Array } array)
        {
            throw Shape(name, "a list of strings");
        }

        var texts = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            texts.Add(item.ValueKind == JsonValueKind.String ? item.GetString() ?? "" : throw Shape(name, "a list of strings"));
        }

        return texts;
    }

    private static JsonElement? ParseText(string json, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return NullToNone(document.RootElement.Clone());
        }
        catch (JsonException)
        {
            throw new ResponseShapeException($"{name} must be a JSON object");
        }
    }

    private JsonElement? Present(string name) =>
        _element.TryGetProperty(name, out var value) ? NullToNone(value) : throw new ResponseShapeException($"{Field(name)} is missing");

    private JsonElement? Find(string name) => _element.TryGetProperty(name, out var value) ? NullToNone(value) : null;

    private static JsonElement? NullToNone(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : value;

    private string? ReadText(JsonElement? element, string name) => element switch
    {
        null => null,
        { ValueKind: JsonValueKind.String } text => text.GetString(),
        _ => throw Shape(name, "a string"),
    };

    private long? ReadInteger(JsonElement? element, string name) => element switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number when number.TryGetInt64(out var value) => value,
        _ => throw Shape(name, "an integer"),
    };

    private decimal? ReadNumber(JsonElement? element, string name) => element switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number when number.TryGetDecimal(out var value) => value,
        _ => throw Shape(name, "a number"),
    };

    private bool? ReadFlag(JsonElement? element, string name) => element switch
    {
        null => null,
        { ValueKind: JsonValueKind.True } => true,
        { ValueKind: JsonValueKind.False } => false,
        _ => throw Shape(name, "a boolean"),
    };

    private JsonElement? ReadObject(JsonElement? element, string name) => element switch
    {
        null => null,
        { ValueKind: JsonValueKind.Object } value => value.Clone(),
        _ => throw Shape(name, "a JSON object"),
    };

    private string Field(string name) => _path == "response" ? name : _path + "." + name;

    private ResponseShapeException Shape(string name, string shape) => new($"{Field(name)} must be {shape}");
}
