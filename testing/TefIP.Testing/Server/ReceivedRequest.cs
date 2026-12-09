using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace TefIP.Testing.Server;

public sealed class ReceivedRequest
{
    private const string HeadEnd = "\r\n\r\n";

    private ReceivedRequest(string method, string target, IReadOnlyDictionary<string, string> headers, byte[] body, int remotePort)
    {
        Method = method;
        Target = target;
        Headers = headers;
        Body = body;
        RemotePort = remotePort;
    }

    public string Method { get; }

    public string Target { get; }

    public IReadOnlyDictionary<string, string> Headers { get; }

    public byte[] Body { get; }

    public int RemotePort { get; }

    public static async Task<ReceivedRequest> ReadAsync(Stream stream, int remotePort)
    {
        var head = await ReadHeadAsync(stream).ConfigureAwait(false);
        var lines = head.Split(["\r\n"], StringSplitOptions.None);
        var requestLine = lines[0].Split(' ');
        var headers = ParseHeaders(lines);
        var length = headers.TryGetValue("content-length", out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : 0;
        var body = await ReadExactlyAsync(stream, length).ConfigureAwait(false);
        return new ReceivedRequest(requestLine[0], requestLine[1], headers, body, remotePort);
    }

    private static async Task<string> ReadHeadAsync(Stream stream)
    {
        var head = new StringBuilder();
        var one = new byte[1];
        while (!head.ToString().EndsWith(HeadEnd, StringComparison.Ordinal))
        {
            if (await stream.ReadAsync(one, 0, 1).ConfigureAwait(false) == 0)
            {
                throw new IOException("The client closed the connection before the request head ended");
            }

            head.Append((char)one[0]);
        }

        return head.ToString(0, head.Length - HeadEnd.Length);
    }

    private static Dictionary<string, string> ParseHeaders(string[] lines)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index < lines.Length; index++)
        {
            var separator = lines[index].IndexOf(':');
            headers[lines[index].Substring(0, separator).Trim()] = lines[index].Substring(separator + 1).Trim();
        }

        return headers;
    }

    private static async Task<byte[]> ReadExactlyAsync(Stream stream, int length)
    {
        var body = new byte[length];
        var read = 0;
        while (read < length)
        {
            var count = await stream.ReadAsync(body, read, length - read).ConfigureAwait(false);
            if (count == 0)
            {
                throw new IOException("The client closed the connection before the body ended");
            }

            read += count;
        }

        return body;
    }
}
