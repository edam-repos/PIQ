using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using PIQ.Infrastructure.Search;

namespace PIQ.UnitTests.Search;

/// <summary>
/// Guards the WI-0008 mapping of the PostgreSQL search schema
/// (<c>Persistence/Scripts/init_postgres_tsvector.sql</c>) without requiring a live server.
/// </summary>
public sealed class PostgreSqlModelTests
{
    private const string DesignTimeConnectionString =
        "Host=localhost;Port=5432;Database=piq_model_test;Username=piq;Password=piq";

    [Fact]
    public void Model_MapsTheSearchAndMetadataTables()
    {
        var model = CreateModel();

        var tables = model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .Where(table => table is not null)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("knowledge_search", tables);
        Assert.Contains("event_metadata", tables);
    }

    [Fact]
    public void JsonColumns_AreMappedAsJsonb()
    {
        var model = CreateModel();

        var metadata = model.FindEntityType(typeof(PIQ.Domain.Search.KnowledgeSearchDocument))!
            .FindProperty(nameof(PIQ.Domain.Search.KnowledgeSearchDocument.MetadataJson));

        var payload = model.FindEntityType(typeof(PIQ.Domain.Search.EventMetadataEntry))!
            .FindProperty(nameof(PIQ.Domain.Search.EventMetadataEntry.PayloadJson));

        Assert.Equal("jsonb", metadata?.GetColumnType());
        Assert.Equal("jsonb", payload?.GetColumnType());
    }

    [Fact]
    public void SearchVector_IsDatabaseGenerated_AndNeverWritten()
    {
        var model = CreateModel();
        var entityType = model.FindEntityType(typeof(PIQ.Domain.Search.KnowledgeSearchDocument));

        Assert.NotNull(entityType);

        var searchVector = entityType!.FindProperty("SearchVector");

        Assert.NotNull(searchVector);
        // OnAddOrUpdate: the database generates the column and EF never supplies a value for it.
        Assert.Equal(ValueGenerated.OnAddOrUpdate, searchVector!.ValueGenerated);
    }

    [Fact]
    public void SourceType_IsStoredAsText()
    {
        var model = CreateModel();
        var sourceType = model.FindEntityType(typeof(PIQ.Domain.Search.KnowledgeSearchDocument))!
            .FindProperty(nameof(PIQ.Domain.Search.KnowledgeSearchDocument.SourceType));

        Assert.NotNull(sourceType);
        Assert.Equal(typeof(string), sourceType!.GetProviderClrType());
        Assert.Equal(32, sourceType.GetMaxLength());
    }

    private static IModel CreateModel()
    {
        var options = new DbContextOptionsBuilder<PostgreSqlDbContext>()
            .UseNpgsql(DesignTimeConnectionString)
            .Options;

        using var context = new PostgreSqlDbContext(options);

        return context.GetService<IDesignTimeModel>().Model;
    }
}
