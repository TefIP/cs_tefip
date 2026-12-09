using System.Text;

namespace TefIP.Internal;

internal static class Content
{
    internal const string OctetStream = "application/octet-stream";
    internal const string XmlText = "application/text";
    internal const string PlainText = "text/plain";

    internal static byte[] NonEmpty(byte[]? bytes, string field) =>
        bytes is { Length: > 0 } ? bytes : throw new TefIPValidationException($"{field} must not be empty");

    internal static byte[] Utf8(string? text, string field) =>
        string.IsNullOrEmpty(text) ? throw new TefIPValidationException($"{field} must not be empty") : Encoding.UTF8.GetBytes(text);
}
