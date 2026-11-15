using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Catalog;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Catalog;

/// <summary>
/// `WI-0047`: the relational (MS-SQL) catalog target. Builds a dedicated provider with
/// <c>PIQ:Content:Target=mssql</c> against the <c>catalog-mssql</c> compose service and re-runs the `WI-0009`
/// acceptance behaviour, so the contract is proven on both back-ends.
/// </summary>
/// <summary>Requires the compose group (docker compose up -d); excluded by --filter Category!=Integration.</summary>
[Trait("Category", "Integration")]
public sealed class RelationalContentCatalogTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    public RelationalContentCatalogTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <summary>
    /// `WI-0055`: a payload larger than any buffer the provider might hold streams through the MS-SQL
    /// <c>varbinary(max)</c> parameter and comes back byte-identical.
    /// </summary>
    [Fact]
    public async Task LargeArtifact_StreamsIntoAndOutOfTheRelationalTarget()
    {
        var opportunityId = Guid.NewGuid();
        const string fileName = "large-exhibit.pdf";
        var payload = new byte[8 * 1024 * 1024];
        new Random(23).NextBytes(payload);

        using var provider = BuildRelationalProvider();
        var catalog = provider.GetRequiredService<IContentCatalog>();

        try
        {
            await StoreAndVerifyAsync(catalog, opportunityId, fileName, payload);
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The relational catalog target requires the compose group: run 'docker compose up -d' and " +
                $"ensure the catalog-mssql service is healthy (port 1434). Underlying error: {exception.Message}");
        }
        finally
        {
            await catalog.DeleteAsync(opportunityId, ContentArtifactCategory.Filing, fileName);
        }
    }

    /// <summary>
    /// `WI-0056`: reads are streamed out of `varbinary(max)` rather than materialised as a `byte[]`, which the
    /// returned stream proves — it is forward-only, so it is a live reader over the column.
    /// </summary>
    [Fact]
    public async Task ReadStream_IsForwardOnlyOverTheRelationalTarget()
    {
        var opportunityId = Guid.NewGuid();
        const string fileName = "streamed-read.bin";
        var payload = new byte[1024 * 1024];
        new Random(31).NextBytes(payload);

        using var provider = BuildRelationalProvider();
        var catalog = provider.GetRequiredService<IContentCatalog>();

        try
        {
            await catalog.StoreAsync(new ContentArtifactUpload
            {
                OpportunityId = opportunityId,
                Category = ContentArtifactCategory.Other,
                FileName = fileName,
                ContentType = "application/octet-stream",
                Content = new MemoryStream(payload),
            });

            var stream = await catalog.OpenReadAsync(opportunityId, ContentArtifactCategory.Other, fileName);

            Assert.NotNull(stream);
            Assert.True(stream!.CanRead);
            Assert.False(stream.CanSeek);

            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            await stream.DisposeAsync();

            Assert.Equal(payload, buffer.ToArray());

            // A second read proves the connection was not left pinned by the first stream.
            await using var second = await catalog.OpenReadAsync(
                opportunityId, ContentArtifactCategory.Other, fileName);

            Assert.NotNull(second);
            await second!.DisposeAsync();
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The relational catalog target requires the compose group: run 'docker compose up -d' and " +
                $"ensure the catalog-mssql service is healthy (port 1434). Underlying error: {exception.Message}");
        }
        finally
        {
            await catalog.DeleteAsync(opportunityId, ContentArtifactCategory.Other, fileName);
        }
    }

    [Fact]
    public async Task BinaryArtifact_RoundTripsThroughTheRelationalTarget()
    {
        var opportunityId = Guid.NewGuid();
        const string fileName = "10-K-relational.pdf";
        var payload = new byte[2048];
        new Random(11).NextBytes(payload);

        using var provider = BuildRelationalProvider();
        var catalog = provider.GetRequiredService<IContentCatalog>();

        try
        {
            await StoreAndVerifyAsync(catalog, opportunityId, fileName, payload);
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The relational catalog target requires the compose group: run 'docker compose up -d' and " +
                $"ensure the catalog-mssql service is healthy (port 1434). Underlying error: {exception.Message}");
        }
        finally
        {
            await catalog.DeleteAsync(opportunityId, ContentArtifactCategory.Filing, fileName);
        }
    }

    [Fact]
    public async Task RelationalTarget_KeepsPerOpportunityIsolation()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        const string fileName = "transcript.txt";

        using var provider = BuildRelationalProvider();
        var catalog = provider.GetRequiredService<IContentCatalog>();

        var firstBytes = "relational target, opportunity one"u8.ToArray();
        var secondBytes = "relational target, opportunity two"u8.ToArray();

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

            Assert.Equal(firstBytes, await ReadAllAsync(
                await catalog.OpenReadAsync(first, ContentArtifactCategory.Transcript, fileName)));
            Assert.Equal(secondBytes, await ReadAllAsync(
                await catalog.OpenReadAsync(second, ContentArtifactCategory.Transcript, fileName)));
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The relational catalog target requires the compose group: run 'docker compose up -d' and " +
                $"ensure the catalog-mssql service is healthy (port 1434). Underlying error: {exception.Message}");
        }
        finally
        {
            await catalog.DeleteAsync(first, ContentArtifactCategory.Transcript, fileName);
            await catalog.DeleteAsync(second, ContentArtifactCategory.Transcript, fileName);
        }
    }

    private static async Task StoreAndVerifyAsync(
        IContentCatalog catalog,
        Guid opportunityId,
        string fileName,
        byte[] payload)
    {
        var stored = await catalog.StoreAsync(new ContentArtifactUpload
        {
            OpportunityId = opportunityId,
            Category = ContentArtifactCategory.Filing,
            FileName = fileName,
            ContentType = "application/pdf",
            Content = new MemoryStream(payload),
        });

        Assert.Equal(payload.LongLength, stored.SizeBytes);
        Assert.True(await catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, fileName));

        var readBack = await catalog.OpenReadAsync(opportunityId, ContentArtifactCategory.Filing, fileName);
        Assert.Equal(payload, await ReadAllAsync(readBack));

        var info = await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Filing, fileName);
        Assert.NotNull(info);
        Assert.Equal(stored.Sha256, info!.Sha256);
    }

    /// <summary>
    /// `WI-0052`: on the relational target the purge is complete — payloads, data leaves and item branches all go,
    /// which is what keeps `PIQ_Catalog` free of per-run residue.
    /// </summary>
    [Fact]
    public async Task PurgeAsync_RemovesEverythingOnTheRelationalTarget()
    {
        var opportunityId = Guid.NewGuid();

        using var provider = BuildRelationalProvider();
        var catalog = provider.GetRequiredService<IContentCatalog>();

        try
        {
            await catalog.StoreAsync(new ContentArtifactUpload
            {
                OpportunityId = opportunityId,
                Category = ContentArtifactCategory.Filing,
                FileName = "purge-me.pdf",
                Content = new MemoryStream(new byte[256]),
            });

            await catalog.StoreAsync(new ContentArtifactUpload
            {
                OpportunityId = opportunityId,
                Category = ContentArtifactCategory.Transcript,
                FileName = "purge-me-too.txt",
                Content = new MemoryStream("transcript"u8.ToArray()),
            });
        }
        catch (SqlException exception)
        {
            Assert.Fail(
                "The relational catalog target requires the compose group: run 'docker compose up -d' and " +
                $"ensure the catalog-mssql service is healthy (port 1434). Underlying error: {exception.Message}");
        }

        var result = await catalog.PurgeAsync(opportunityId);

        Assert.Equal(2, result.PayloadsDeleted);
        Assert.Equal(2, result.MetadataDeleted);
        Assert.Equal(0, result.BranchesRetained);
        Assert.True(result.IsComplete);

        Assert.False(await catalog.ExistsAsync(opportunityId, ContentArtifactCategory.Filing, "purge-me.pdf"));
        Assert.Null(await catalog.GetInfoAsync(opportunityId, ContentArtifactCategory.Transcript, "purge-me-too.txt"));
    }

    private static async Task<byte[]> ReadAllAsync(Stream? stream)
    {
        Assert.NotNull(stream);

        using var buffer = new MemoryStream();
        await stream!.CopyToAsync(buffer);
        await stream.DisposeAsync();

        return buffer.ToArray();
    }

    /// <summary>
    /// A provider with only the catalog registered, pointed at the relational target. The DSN comes from the
    /// host's configuration so no secret is duplicated in test code.
    /// </summary>
    private ServiceProvider BuildRelationalProvider()
    {
        var hostConfiguration = _factory.Services.GetRequiredService<IConfiguration>();
        var connectionString = hostConfiguration.GetConnectionString("PiqCatalog");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            $"ConnectionStrings:PiqCatalog must be configured for this test; see compose.yaml and " +
            $"appsettings.Development.json. Current value: '{connectionString}'.");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PIQ:Content:Target"] = "mssql",
                ["PIQ:Content:ContainerId"] = "PIQ.Content",
                ["ConnectionStrings:PiqCatalog"] = connectionString,
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddPiqContentCatalog(configuration)
            .BuildServiceProvider();
    }
}
