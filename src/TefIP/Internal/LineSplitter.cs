using System.Collections.Generic;
using System.Text;

namespace TefIP.Internal;

internal sealed class LineSplitter
{
    private const byte LineFeed = (byte)'\n';
    private const byte CarriageReturn = (byte)'\r';
    private readonly List<byte> _pending = [];

    internal IReadOnlyList<string> Push(byte[] buffer, int count)
    {
        var lines = new List<string>();
        for (var index = 0; index < count; index++)
        {
            if (buffer[index] == LineFeed)
            {
                lines.Add(TakePending());
                continue;
            }

            _pending.Add(buffer[index]);
        }

        return lines;
    }

    internal IReadOnlyList<string> Finish() => _pending.Count == 0 ? [] : [TakePending()];

    private string TakePending()
    {
        var bytes = _pending.ToArray();
        _pending.Clear();
        var length = bytes.Length > 0 && bytes[bytes.Length - 1] == CarriageReturn ? bytes.Length - 1 : bytes.Length;
        return Encoding.UTF8.GetString(bytes, 0, length);
    }
}
