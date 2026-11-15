using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Catalog;

/// <summary>
/// The `WI-0009` acceptance behaviour, now exercised through the **configured** target. Since `WAVE-1.7`
/// (`WI-0048`) the Development environment resolves <c>PIQ:Content:Target=mssql</c>, so these three tests are the
/// "criteria still pass on relational storage" evidence, while <c>EdamContentCatalogTests</c> keeps the
/// file-system arm covered without a database.
/// </summary>
/// <summary>Requires the compose group (docker compose up -d); excluded by --filter Category!=Integration.</summary>
[Trait("Category", "Integration")]
public sealed class ContentCatalogTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    public ContentCatalogTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public Task BinaryArtifact_RoundTripsThroughCatalogContracts()
    {
        var opportunityId = Guid.NewGuid();
        const string fileName = "10-K-2026.pdf";
        var payload = BuildBinaryPayload(seed: 7, length: 4096);

        return RunAsync(async catalog =>
        {
            try
            {
                var stored = await catalog.StoreAsync(new ContentArtifactUpload
                {
                    OpportunityId = opportunityId,
                    Category = ContentArtifactCategory.Filing,
                    FileName = fileName,
                    ContentType = "application/pdf",
                    Content = new MemoryStream(payload),
                });

                Assert.Equal(opportunityId, stored.OpportunityId);
                Assert.Equal(payload.LongLength, stored.SizeBytes);
                Assert.Equal(ContentArtifactCategory.Filing, stored.Category);
                Assert.EndsWith($"/{fileName}", stored.CatalogPath, StringComparison.Ordinal);

                Assert.True(await catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, fileName));

                await using var readBack = await catalog.OpenReadAsync(
                    opportunityId, ContentArtifactCategory.Filing, fileName);

                Assert.NotNull(readBack);

                using var buffer = new MemoryStream();
                await readBack!.CopyToAsync(buffer);

                Assert.Equal(payload, buffer.ToArray());

                var info = await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Filing, fileName);

                Assert.NotNull(info);
                Assert.Equal(stored.Sha256, info!.Sha256);
                Assert.Equal("application/pdf", info.ContentType);
            }
            finally
            {
                await catalog.DeleteAsync(opportunityId, ContentArtifactCategory.Filing, fileName);
            }

            Assert.False(await catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, fileName));
            Assert.Null(await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Filing, fileName));
        });
    }

    [Fact]
    public Task Artifacts_AreScopedPerOpportunityAndCategory()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        const string fileName = "transcript.txt";

        return RunAsync(async catalog =>
        {
            var firstBytes = "first opportunity transcript"u8.ToArray();
            var secondBytes = "second opportunity transcript"u8.ToArray();

            try
            {
                await catalog.StoreAsync(new ContentArtifactUpload
                {
                    OpportunityId = first,
                    Category = ContentArtifactCategory.Transcript,
                    FileName = fileName,
                    ContentType = "text/plain",
                    Content = new MemoryStream(firstBytes),
                });

                await catalog.StoreAsync(new ContentArtifactUpload
                {
                    OpportunityId = second,
                    Category = ContentArtifactCategory.Transcript,
                    FileName = fileName,
                    ContentType = "text/plain",
                    Content = new MemoryStream(secondBytes),
                });

                // Same file name, different opportunity: the addressing must not collide.
                await using var firstRead = await catalog.OpenReadAsync(
                    first, ContentArtifactCategory.Transcript, fileName);
                await using var secondRead = await catalog.OpenReadAsync(
                    second, ContentArtifactCategory.Transcript, fileName);

                Assert.NotNull(firstRead);
                Assert.NotNull(secondRead);

                using var firstBuffer = new MemoryStream();
                using var secondBuffer = new MemoryStream();
                await firstRead!.CopyToAsync(firstBuffer);
                await secondRead!.CopyToAsync(secondBuffer);

                Assert.Equal(firstBytes, firstBuffer.ToArray());
                Assert.Equal(secondBytes, secondBuffer.ToArray());

                // A different category is a different namespace as well.
                Assert.False(await catalog.ExistsAsync(first, ContentArtifactCategory.ResearchReport, fileName));
            }
            finally
            {
                await catalog.DeleteAsync(first, ContentArtifactCategory.Transcript, fileName);
                await catalog.DeleteAsync(second, ContentArtifactCategory.Transcript, fileName);
            }
        });
    }

    [Fact]
    public Task StoringTheSameArtifactTwice_ReplacesPayloadAndMetadata()
    {
        var opportunityId = Guid.NewGuid();
        const string fileName = "research-note.md";

        return RunAsync(async catalog =>
        {
            try
            {
                await catalog.StoreAsync(new ContentArtifactUpload
                {
                    OpportunityId = opportunityId,
                    Category = ContentArtifactCategory.ResearchReport,
                    FileName = fileName,
                    ContentType = "text/markdown",
                    Content = new MemoryStream("v1"u8.ToArray()),
                });

                var replaced = await catalog.StoreAsync(new ContentArtifactUpload
                {
                    OpportunityId = opportunityId,
                    Category = ContentArtifactCategory.ResearchReport,
                    FileName = fileName,
                    ContentType = "text/markdown",
                    Content = new MemoryStream("v2-longer"u8.ToArray()),
                });

                await using var readBack = await catalog.OpenReadAsync(
                    opportunityId, ContentArtifactCategory.ResearchReport, fileName);

                Assert.NotNull(readBack);

                using var buffer = new MemoryStream();
                await readBack!.CopyToAsync(buffer);

                Assert.Equal("v2-longer"u8.ToArray(), buffer.ToArray());
                Assert.Equal(replaced.SizeBytes, buffer.Length);

                var info = await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.ResearchReport, fileName);
                Assert.NotNull(info);
                Assert.Equal(replaced.Sha256, info!.Sha256);
            }
            finally
            {
                await catalog.DeleteAsync(opportunityId, ContentArtifactCategory.ResearchReport, fileName);
            }
        });
    }

    /// <summary>
    /// Resolves the catalog from the application's own container (whatever target Development configures) and
    /// turns an unreachable database into an actionable instruction instead of a raw socket error.
    /// </summary>
    private async Task RunAsync(Func<IContentCatalog, Task> body)
    {
        using var scope = _factory.Services.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<IContentCatalog>();

        try
        {
            await body(catalog);
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The configured content-catalog target is unreachable. Start the compose group with " +
                $"'docker compose up -d' (catalog-mssql on port 1434). Underlying error: {exception.Message}");
        }
    }

    private static byte[] BuildBinaryPayload(int seed, int length)
    {
        var payload = new byte[length];
        new Random(seed).NextBytes(payload);

        return payload;
    }
}
