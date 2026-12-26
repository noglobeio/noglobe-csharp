using System.Net;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;

namespace Noglobe;

/// <summary>What a request sends. It never closes the stream, which belongs to the caller.</summary>
internal sealed class Body
{
    private readonly long start;

    public Body(byte[] data)
        : this(new MemoryStream(data, writable: false), null)
    {
    }

    public Body(Stream source, long? size)
    {
        if (!source.CanRead)
        {
            throw new ArgumentException("the stream cannot be read");
        }
        Source = source;
        CanRepeat = source.CanSeek;
        if (CanRepeat)
        {
            start = source.Position;
            Size = Math.Max(0, source.Length - start);
            if (size is not null && size != Size)
            {
                throw new ArgumentException($"the size is {size}, but the stream has {Size} bytes");
            }
        }
        else
        {
            Size = size is >= 0 ? size.Value : throw new ArgumentException("a stream that cannot seek needs its size");
        }
    }

    public Stream Source { get; }

    public long Size { get; }

    /// <summary>Whether the content can be read once more: first for the digest, then to send it, and to send it again.</summary>
    public bool CanRepeat { get; }

    public async Task<string> DigestAsync(CancellationToken cancel)
    {
        Rewind();
        return Convert.ToHexString(await SHA256.HashDataAsync(Source, cancel).ConfigureAwait(false)).ToLowerInvariant();
    }

    public void Rewind()
    {
        if (CanRepeat)
        {
            Source.Position = start;
        }
    }
}

/// <summary>Sends a <see cref="Body"/> piece by piece and checks its size.</summary>
/// <param name="body">What to send</param>
/// <param name="idle">Ends the request; the time that the caller's stream needs does not count</param>
/// <param name="idleLimit">How long the connection may take for one piece</param>
internal sealed class BodyContent(Body body, CancellationTokenSource idle, TimeSpan idleLimit) : HttpContent
{
    public const int PieceSize = 64 * 1024;

    /// <summary>Why the stream of the caller could not be sent, if it was that.</summary>
    public ExceptionDispatchInfo? SourceFailure { get; private set; }

    protected override bool TryComputeLength(out long length)
    {
        length = body.Size;
        return true;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancel)
    {
        var piece = new byte[(int)Math.Clamp(body.Size, 1, PieceSize)];
        var left = body.Size;
        body.Rewind();
        do
        {
            idle.CancelAfter(Timeout.InfiniteTimeSpan);
            var count = await ReadPieceAsync(piece, left, cancel).ConfigureAwait(false);
            idle.CancelAfter(idleLimit);
            await stream.WriteAsync(piece.AsMemory(0, count), cancel).ConfigureAwait(false);
            left -= count;
        }
        while (left > 0);
    }

    /// <summary>The next piece, or an error before the last one is sent if the size is wrong.</summary>
    private async Task<int> ReadPieceAsync(byte[] piece, long left, CancellationToken cancel)
    {
        try
        {
            var count = left == 0 ? 0 : await body.Source.ReadAsync(piece.AsMemory(0, (int)Math.Min(left, piece.Length)), cancel).ConfigureAwait(false);
            if (count == 0 && left > 0)
            {
                throw new ArgumentException("the stream is shorter than its size");
            }
            if (count == left && await body.Source.ReadAsync(new byte[1], cancel).ConfigureAwait(false) > 0)
            {
                throw new ArgumentException("the stream is longer than its size");
            }
            return count;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            SourceFailure = ExceptionDispatchInfo.Capture(e);
            throw;
        }
    }
}

/// <summary>The content of an answer. It fails if the connection is silent for too long, and closes the answer with itself.</summary>
internal sealed class AnswerStream(HttpResponseMessage response, Stream content, TimeSpan idleLimit) : Stream
{
    public override bool CanRead => content.CanRead;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        idle.CancelAfter(idleLimit);
        try
        {
            return await content.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException e)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new TimeoutException("the connection was silent for too long", e);
        }
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count) =>
        ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            response.Dispose();
        }
        base.Dispose(disposing);
    }
}
