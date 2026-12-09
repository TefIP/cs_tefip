using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace TefIP.Testing.Server;

public sealed class LocalServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<ReceivedRequest> _received = new();
    private readonly Task _accepting;

    private LocalServer()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Url = $"http://127.0.0.1:{Port}";
        _accepting = Task.Run(AcceptAsync);
    }

    public string Url { get; }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public int RequestCount => _received.Count;

    public static LocalServer Start() => new();

    public static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
        _ = _accepting.ContinueWith(static _ => { }, TaskScheduler.Default);
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is ObjectDisposedException or SocketException)
            {
                return;
            }

            _ = Task.Run(() => ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            try
            {
                var request = await ReceivedRequest.ReadAsync(stream, ((IPEndPoint)client.Client.RemoteEndPoint!).Port).ConfigureAwait(false);
                _received.Enqueue(request);
                await LocalServerRoutes.AnswerAsync(request, stream).ConfigureAwait(false);
            }
            catch (IOException)
            {
            }
        }
    }
}
