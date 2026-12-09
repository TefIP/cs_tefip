using System;
using System.Collections.Generic;
using System.Text.Json;

namespace TefIP.Internal;

internal static class JsonDetails
{
    internal static JsonElement? From(IReadOnlyDictionary<string, object?>? details, string field)
    {
        if (details is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.SerializeToElement(details);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or JsonException or InvalidOperationException)
        {
            throw new TefIPValidationException($"{field} must hold only values that serialize to JSON");
        }
    }
}
