using System.Security.Cryptography;

namespace PIQ.Infrastructure.Catalog;

/// <summary>
/// Read-through stream that hashes and measures whatever passes through it, so an artifact is hashed in the same
/// pass that stores it instead of being buffered whole (WAVE-1.8 hardening).
/// <para>
/// The stream is forward-only and does not own the inner stream: disposing it leaves the caller's stream open.
/// </para>
/// </summary>
internal sealed class HashingReadStream : Stream
{
    private readonly Stream _inner;
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private string? _hashHex;

    /// <summary>Wraps <paramref name="inner"/> and starts hashing as soon as it is read.</summary>
    /// <param name="inner">The caller-owned upload stream.</param>
    public HashingReadStream(Stream inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <summary>Bytes handed to the content provider so far — the artifact's stored size.</summary>
    public long BytesRead { get; private set; }

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>The SHA-256 (upper-case hex) of everything read so far. Call after the write completes.</summary>
    /// <returns>64-character hex digest.</returns>
    public string GetHashHex()
    {
        _hashHex ??= Convert.ToHexString(_hash.GetHashAndReset());

        return _hashHex;
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        var read = _inner.Read(buffer, offset, count);
        Absorb(buffer.AsSpan(offset, read));

        return read;
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        var read = _inner.Read(buffer);
        Absorb(buffer[..read]);

        return read;
    }

    /// <inheritdoc />
    public override async Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        var read = await _inner.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        Absorb(buffer.AsSpan(offset, read));

        return read;
    }

    /// <inheritdoc />
    public override async ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default)
    {
        var read = await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        Absorb(buffer.Span[..read]);

        return read;
    }

    /// <inheritdoc />
    public override void Flush()
    {
        // Nothing buffered on this side.
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hash.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Absorb(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return;
        }

        _hash.AppendData(data);
        BytesRead += data.Length;
    }
}
