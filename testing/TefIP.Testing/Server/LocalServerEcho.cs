using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace TefIP.Testing.Server;

public sealed class LocalServerEcho
{
    public string Method { get; set; } = "";

    public string Target { get; set; } = "";

    public Dictionary<string, string> Headers { get; set; } = [];

    public string Body { get; set; } = "";

    public int RemotePort { get; set; }

    public string? Header(string name) => Headers.TryGetValue(name.ToUpperInvariant(), out var value) ? value : null;

    public static async Task<LocalServerEcho> ReadAsync(Stream body)
    {
        using var reader = new StreamReader(body);
        return JsonSerializer.Deserialize<LocalServerEcho>(await reader.ReadToEndAsync().ConfigureAwait(false))!;
    }
}
