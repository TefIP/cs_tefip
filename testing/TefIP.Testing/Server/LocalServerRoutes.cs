using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace TefIP.Testing.Server;

public static class LocalServerRoutes
{
    public const string Echo = "/echo";
    public const string Redirect = "/redirect";
    public const string Hang = "/hang";
    public const string Stream = "/stream";
    public const string Busy = "/busy";
    public const string Drop = "/drop";
    public const string Close = "/close";

    public static readonly TimeSpan HangDelay = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan StreamPause = TimeSpan.FromSeconds(1.5);

    public static async Task AnswerAsync(ReceivedRequest request, System.IO.Stream stream)
    {
        var path = request.Target.Split('?')[0];
        if (path == Close)
        {
            return;
        }

        var answer = path switch
        {
            Redirect => WriteAsync(stream, "307 Temporary Redirect", "text/plain", "redirect", "Location: /target\r\n"),
            Hang => HangAsync(stream),
            Stream => StreamAsync(stream),
            Busy => WriteAsync(stream, "503 Service Unavailable", "application/json", "{\"code\":503,\"message\":\"busy\"}"),
            Drop => DropAsync(stream),
            _ => WriteAsync(stream, "201 Created", "application/json", EchoOf(request)),
        };
        await answer.ConfigureAwait(false);
    }

    private static async Task HangAsync(System.IO.Stream stream)
    {
        await Task.Delay(HangDelay).ConfigureAwait(false);
        await WriteAsync(stream, "200 OK", "text/plain", "late").ConfigureAwait(false);
    }

    private static async Task StreamAsync(System.IO.Stream stream)
    {
        await SendAsync(stream, "HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nTransfer-Encoding: chunked\r\nConnection: close\r\n\r\n2\r\na\n\r\n").ConfigureAwait(false);
        await Task.Delay(StreamPause).ConfigureAwait(false);
        await SendAsync(stream, "2\r\nb\n\r\n0\r\n\r\n").ConfigureAwait(false);
    }

    private static Task DropAsync(System.IO.Stream stream) =>
        SendAsync(stream, "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 100\r\nConnection: close\r\n\r\n{\"nsu\":");

    private static Task WriteAsync(System.IO.Stream stream, string status, string contentType, string body, string extraHeaders = "")
    {
        var length = Encoding.UTF8.GetByteCount(body);
        return SendAsync(stream, $"HTTP/1.1 {status}\r\nContent-Type: {contentType}\r\nContent-Length: {length}\r\n{extraHeaders}Connection: close\r\n\r\n{body}");
    }

    private static async Task SendAsync(System.IO.Stream stream, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
        await stream.FlushAsync().ConfigureAwait(false);
    }

    private static string EchoOf(ReceivedRequest request) => JsonSerializer.Serialize(new LocalServerEcho
    {
        Method = request.Method,
        Target = request.Target,
        Headers = request.Headers.ToDictionary(header => header.Key.ToUpperInvariant(), header => header.Value),
        Body = Encoding.UTF8.GetString(request.Body),
        RemotePort = request.RemotePort,
    });
}
