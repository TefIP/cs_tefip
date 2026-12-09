using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TefIP.Testing.Fakes;

public sealed class ChunkedStream(IEnumerable<byte[]> chunks, Exception? failure = null, bool hangAtEnd = false) : Stream
{
    private readonly Queue<byte[]> _chunks = new(chunks);

    public bool Disposed { get; private set; }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public static ChunkedStream OfText(IEnumerable<string> chunks, Exception? failure = null, bool hangAtEnd = false) =>
        new(chunks.Select(chunk => Encoding.UTF8.GetBytes(chunk)), failure, hangAtEnd);

    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count).GetAwaiter().GetResult();

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_chunks.Count > 0)
        {
            return Take(buffer, offset, count);
        }

        if (failure is not null)
        {
            throw failure;
        }

        if (hangAtEnd)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return 0;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        Disposed = true;
        base.Dispose(disposing);
    }

    private int Take(byte[] buffer, int offset, int count)
    {
        var chunk = _chunks.Dequeue();
        var taken = Math.Min(count, chunk.Length);
        Array.Copy(chunk, 0, buffer, offset, taken);
        if (taken < chunk.Length)
        {
            var rest = new byte[chunk.Length - taken];
            Array.Copy(chunk, taken, rest, 0, rest.Length);
            var remaining = _chunks.ToArray();
            _chunks.Clear();
            _chunks.Enqueue(rest);
            foreach (var next in remaining)
            {
                _chunks.Enqueue(next);
            }
        }

        return taken;
    }
}
