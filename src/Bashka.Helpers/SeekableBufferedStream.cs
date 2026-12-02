namespace Bashka.Helpers;

/// <summary>
///     Vibe-coded! I looked thru just briefly, but it's supposed to be simple
///     Makes a forward-only stream seekable: everything read from the source is kept,
///     so seeking back is served from memory and seeking forward reads the source on demand
/// </summary>
/// <param name="length">Known length of the source, otherwise asking for it reads the source to its end</param>
public sealed class SeekableBufferedStream(Stream source, long? length = null) : Stream
{
    private const int ChunkSize = 64 * 1024;

    private readonly MemoryStream _buffer = new();
    private long _position;
    private bool _sourceEnded;

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;

    public override long Length
    {
        get
        {
            if (length is { } known) return known;
            Fill(long.MaxValue);
            return _buffer.Length;
        }
    }

    public override long Position
    {
        get => _position;
        set => Seek(value, SeekOrigin.Begin);
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        Fill(_position + buffer.Length);
        int count = (int)Math.Clamp(_buffer.Length - _position, 0, buffer.Length);
        _buffer.GetBuffer().AsSpan((int)_position, count).CopyTo(buffer);
        _position += count;
        return count;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        long position = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => Length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };
        ArgumentOutOfRangeException.ThrowIfNegative(position, nameof(offset));
        return _position = position;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            source.Dispose();
            _buffer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Fill(long upTo)
    {
        if (_sourceEnded || _buffer.Length >= upTo) return;

        _buffer.Seek(0, SeekOrigin.End);
        byte[] chunk = new byte[ChunkSize];
        while (_buffer.Length < upTo)
        {
            int read = source.Read(chunk, 0, chunk.Length);
            if (read == 0)
            {
                _sourceEnded = true;
                return;
            }

            _buffer.Write(chunk, 0, read);
        }
    }
}
