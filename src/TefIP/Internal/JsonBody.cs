using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TefIP.Internal;

internal static class JsonBody
{
    internal const string ContentType = "application/json";

    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    internal static byte[] Object(Action<Utf8JsonWriter> writeProperties) =>
        Value(writer =>
        {
            writer.WriteStartObject();
            writeProperties(writer);
            writer.WriteEndObject();
        });

    internal static byte[] Value(Action<Utf8JsonWriter> writeValue)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            writeValue(writer);
        }

        return stream.ToArray();
    }

    internal static string Text(Action<Utf8JsonWriter> writeProperties) => Encoding.UTF8.GetString(Object(writeProperties));
}
