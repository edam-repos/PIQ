using Edam.Data.Catalog.FileSystem;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Domain.Content;
using PIQ.Infrastructure.Catalog;

namespace PIQ.UnitTests.Catalog;

/// <summary>
/// Guards the WI-0009 addressing rules: catalog paths are built from opportunity, category and a single
/// file-name segment, so an artifact can never escape its container tree.
/// </summary>
public sealed class EdamContentCatalogTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "piq-catalog-unit-" + Guid.NewGuid().ToString("N"));
    private readonly EdamContentCatalog _catalog;

    public EdamContentCatalogTests()
    {
        var options = new ContentCatalogOptions { Root = _root };
        _catalog = new EdamContentCatalog(
            new FileSystemCatalogStore(_root),
            new FileSystemContentStore(_root),
            options,
            NullLogger<EdamContentCatalog>.Instance);
    }

    [Theory]
    [InlineData("../escape.pdf")]
    [InlineData("nested/file.pdf")]
    [InlineData(@"nested\file.pdf")]
    [InlineData("..")]
    public async Task StoreAsync_RejectsFileNamesThatAreNotASingleSegment(string fileName)
    {
        var upload = new ContentArtifactUpload
        {
            OpportunityId = Guid.NewGuid(),
            Category = ContentArtifactCategory.Filing,
            FileName = fileName,
            Content = new MemoryStream([1, 2, 3]),
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _catalog.StoreAsync(upload));
    }

    [Fact]
    public async Task StoreAsync_RequiresAnOpportunity()
    {
        var upload = new ContentArtifactUpload
        {
            OpportunityId = Guid.Empty,
            Category = ContentArtifactCategory.Filing,
            FileName = "filing.pdf",
            Content = new MemoryStream([1, 2, 3]),
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _catalog.StoreAsync(upload));
    }

    [Fact]
    public async Task StoreAsync_RejectsAnUnknownCategory()
    {
        var upload = new ContentArtifactUpload
        {
            OpportunityId = Guid.NewGuid(),
            Category = (ContentArtifactCategory)99,
            FileName = "filing.pdf",
            Content = new MemoryStream([1, 2, 3]),
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _catalog.StoreAsync(upload));
    }

    /// <summary>
    /// The file-system arm stays fully covered without a database: since `WI-0048` the Development environment
    /// targets MS-SQL, so this test is what guards the offline/test provider.
    /// </summary>
    [Fact]
    public async Task FileSystemTarget_StoresReadsAndDeletesArtifacts()
    {
        var opportunityId = Guid.NewGuid();
        var payload = new byte[512];
        new Random(3).NextBytes(payload);

        var stored = await _catalog.StoreAsync(new ContentArtifactUpload
        {
            OpportunityId = opportunityId,
            Category = ContentArtifactCategory.ResearchReport,
            FileName = "note.md",
            ContentType = "text/markdown",
            Content = new MemoryStream(payload),
        });

        Assert.Equal(payload.LongLength, stored.SizeBytes);
        Assert.True(await _catalog.ExistsAsync(opportunityId, ContentArtifactCategory.ResearchReport, "note.md"));

        var readBack = await _catalog.OpenReadAsync(opportunityId, ContentArtifactCategory.ResearchReport, "note.md");
        Assert.NotNull(readBack);

        using var buffer = new MemoryStream();
        await readBack!.CopyToAsync(buffer);
        await readBack.DisposeAsync();

        Assert.Equal(payload, buffer.ToArray());

        Assert.True(await _catalog.DeleteAsync(opportunityId, ContentArtifactCategory.ResearchReport, "note.md"));
        Assert.False(await _catalog.ExistsAsync(opportunityId, ContentArtifactCategory.ResearchReport, "note.md"));
        Assert.Null(await _catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.ResearchReport, "note.md"));
    }

    /// <summary>
    /// `WI-0049`: an artifact is hashed in the same pass that stores it, from a forward-only stream — the adapter
    /// must not need to rewind or buffer the payload to compute size and SHA-256.
    /// </summary>
    [Fact]
    public async Task StoreAsync_HashesAForwardOnlyStreamInOnePass()
    {
        var opportunityId = Guid.NewGuid();
        var payload = new byte[1024 * 1024];
        new Random(17).NextBytes(payload);

        var stored = await _catalog.StoreAsync(new ContentArtifactUpload
        {
            OpportunityId = opportunityId,
            Category = ContentArtifactCategory.Filing,
            FileName = "large-10-K.pdf",
            ContentType = "application/pdf",
            Content = new ForwardOnlyStream(payload),
        });

        Assert.Equal(payload.LongLength, stored.SizeBytes);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload)), stored.Sha256);

        await using var readBack = await _catalog.OpenReadAsync(
            opportunityId, ContentArtifactCategory.Filing, "large-10-K.pdf");

        Assert.NotNull(readBack);

        using var buffer = new MemoryStream();
        await readBack!.CopyToAsync(buffer);
        await readBack.DisposeAsync();

        Assert.Equal(payload, buffer.ToArray());

        await _catalog.DeleteAsync(opportunityId, ContentArtifactCategory.Filing, "large-10-K.pdf");
    }

    /// <summary>
    /// `WI-0050`: the write order is bytes → metadata, so a content-seam failure must leave no catalogued artifact
    /// behind — an orphaned payload is recoverable, a dangling metadata leaf is not.
    /// </summary>
    [Fact]
    public async Task StoreAsync_WhenTheContentWriteFails_LeavesNoMetadata()
    {
        var opportunityId = Guid.NewGuid();
        var catalog = new EdamContentCatalog(
            new FileSystemCatalogStore(_root),
            new ThrowingContentStore(),
            new ContentCatalogOptions { Root = _root },
            NullLogger<EdamContentCatalog>.Instance);

        await Assert.ThrowsAsync<IOException>(() => catalog.StoreAsync(new ContentArtifactUpload
        {
            OpportunityId = opportunityId,
            Category = ContentArtifactCategory.Filing,
            FileName = "failed.pdf",
            Content = new MemoryStream([9, 9, 9]),
        }));

        Assert.Null(await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Filing, "failed.pdf"));
        Assert.False(await catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, "failed.pdf"));
    }

    /// <summary>
    /// `WI-0054`: purging an opportunity removes payloads, metadata leaves <b>and</b> the category branches, on
    /// every back-end — the provider contract's `DeleteItem` covers the file-system store too.
    /// </summary>
    [Fact]
    public async Task PurgeAsync_RemovesTheWholeOpportunitySubtree()
    {
        var opportunityId = Guid.NewGuid();

        foreach (var (category, name) in new[]
                 {
                     (ContentArtifactCategory.Filing, "a.pdf"),
                     (ContentArtifactCategory.Transcript, "b.txt"),
                 })
        {
            await _catalog.StoreAsync(new ContentArtifactUpload
            {
                OpportunityId = opportunityId,
                Category = category,
                FileName = name,
                Content = new MemoryStream([1, 2, 3, 4]),
            });
        }

        var result = await _catalog.PurgeAsync(opportunityId);

        Assert.Equal(2, result.PayloadsDeleted);
        Assert.Equal(2, result.MetadataDeleted);
        Assert.Equal(0, result.BranchesRetained);
        Assert.True(result.IsComplete);

        Assert.False(await _catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, "a.pdf"));
        Assert.Null(await _catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Transcript, "b.txt"));
    }

    /// <summary>Removes the isolated catalog root created for the test.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    /// <summary>A stream that can only be read forwards — no seek, so buffering would be the only way to rewind.</summary>
    private sealed class ForwardOnlyStream : Stream
    {
        private readonly byte[] _payload;
        private int _position;

        public ForwardOnlyStream(byte[] payload) => _payload = payload;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var remaining = Math.Min(count, _payload.Length - _position);
            Array.Copy(_payload, _position, buffer, offset, remaining);
            _position += remaining;

            return remaining;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var count = Math.Min(buffer.Length, _payload.Length - _position);
            _payload.AsSpan(_position, count).CopyTo(buffer.Span);
            _position += count;

            return new ValueTask<int>(count);
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>A content seam that always fails, to prove the write ordering (bytes first, metadata second).</summary>
    private sealed class ThrowingContentStore : Edam.Data.Catalog.Contracts.IContentStore
    {
        public Task<Stream?> OpenReadAsync(string resourcePath, CancellationToken ct = default)
            => Task.FromResult<Stream?>(null);

        public Task WriteAsync(string resourcePath, Stream content, CancellationToken ct = default)
            => throw new IOException($"Content seam unavailable for '{resourcePath}'.");

        public Task<bool> DeleteAsync(string resourcePath, CancellationToken ct = default)
            => Task.FromResult(false);

        public Task<bool> ExistsAsync(string resourcePath, CancellationToken ct = default)
            => Task.FromResult(false);
    }
}
