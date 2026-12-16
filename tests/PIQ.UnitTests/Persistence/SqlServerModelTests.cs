using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using PIQ.Infrastructure.Persistence;

namespace PIQ.UnitTests.Persistence;

/// <summary>
/// Guards the WI-0005 acceptance criteria: the EF Core model must define proper primary keys, foreign key
/// constraints, indexes and precision settings for every canonical contract, without altering PIQ 05
/// (DEC-006 keeps the contracts untouched and uses shadow surrogate keys).
/// </summary>
public sealed class SqlServerModelTests
{
    private const string DesignTimeConnectionString =
        "Server=localhost,1433;Database=PIQ_ModelTest;Trusted_Connection=True;TrustServerCertificate=True;";

    private static readonly string[] ExpectedTables =
    [
        "Opportunities",
        "SecurityIdentities",
        "CompanyProfiles",
        "CompanyProducts",
        "CompanyServices",
        "IndustryProfiles",
        "IndustryTrends",
        "IndustryRisks",
        "IndustryEvents",
        "OpportunityMetrics",
        "OpportunityMetricAssessments",
        "ExpectationScenarioAssessments",
        "EventRecalibrations",
        "UserNotifications",
        "InvestmentTheses",
        "ThesisAssumptions",
        "ThesisRiskFactors",
        "ThesisCatalysts",
        "ThesisLifecycleTransitions",
        "ThesisHealthAssessments",
        "ThesisContentRevisions",
        "FinancialPeriods",
        "SegmentPerformances",
        "ConsensusPeriods",
        "EarningsIntelligence",
        "MarketStatistics",
        "TradeBars",
        "OptionContracts",
        "CorporateEvents",
        "NewsItems",
        "PerformanceRecords",
        "ExpectationRecords",
        "KnowledgeArtifacts",
    ];

    [Fact]
    public void Model_MapsEveryCanonicalTable()
    {
        var model = CreateModel();

        var tables = model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .Where(table => table is not null)
            .Select(table => table!)
            .ToHashSet(StringComparer.Ordinal);

        var missing = ExpectedTables.Where(table => !tables.Contains(table)).ToArray();

        Assert.True(missing.Length == 0, $"Missing tables: {string.Join(", ", missing)}");
    }

    [Fact]
    public void EveryEntityType_DeclaresAPrimaryKey()
    {
        var model = CreateModel();

        foreach (var entityType in model.GetEntityTypes())
        {
            var primaryKey = entityType.FindPrimaryKey();

            Assert.True(
                primaryKey is { Properties.Count: > 0 },
                $"Entity type '{entityType.DisplayName()}' does not declare a primary key.");
        }
    }

    [Fact]
    public void NonRootEntityTypes_ReferenceTheirAggregateOrThesis()
    {
        var model = CreateModel();

        var root = model.FindEntityType(typeof(PIQ.Domain.Models.OpportunityItem));
        Assert.NotNull(root);

        // The platform has a small number of roots besides the opportunity aggregate: the analyst's ticker groups
        // (WAVE-4.15) and the panel registry (WAVE-4.17) are organisational records with no owning aggregate, so the
        // rule "every entity belongs to a root" is stated as "every entity belongs to one of these roots".
        var otherRoots = new[]
        {
            typeof(PIQ.Domain.Models.TickerGroup),
            typeof(PIQ.Domain.Models.PanelRegistration),
            // WAVE-6.3: the applied MOIF weight contract is a platform-level record, not a property of one opportunity.
            typeof(PIQ.Domain.Models.ScoringWeightProfile),
        };

        foreach (var entityType in model.GetEntityTypes())
        {
            if (entityType == root || otherRoots.Contains(entityType.ClrType))
            {
                continue;
            }

            var foreignKeys = entityType.GetForeignKeys().ToArray();

            Assert.True(
                foreignKeys.Length > 0,
                $"Entity type '{entityType.DisplayName()}' declares no foreign key back to its owner.");

            Assert.All(foreignKeys, foreignKey => Assert.NotEmpty(foreignKey.Properties));
        }
    }

    [Fact]
    public void EveryDecimalProperty_DeclaresPrecisionAndScale()
    {
        var model = CreateModel();
        var problems = new List<string>();

        foreach (var entityType in model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType != typeof(decimal))
                {
                    continue;
                }

                if (property.GetPrecision() is null || property.GetScale() is null)
                {
                    problems.Add($"{entityType.DisplayName()}.{property.Name}");
                }
            }
        }

        Assert.True(problems.Count == 0, $"Decimal columns without precision: {string.Join(", ", problems)}");
    }

    [Fact]
    public void EveryStringProperty_DeclaresLengthOrColumnType()
    {
        var model = CreateModel();
        var problems = new List<string>();

        foreach (var entityType in model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType != typeof(string))
                {
                    continue;
                }

                if (property.GetMaxLength() is null && property.GetColumnType() is null)
                {
                    problems.Add($"{entityType.DisplayName()}.{property.Name}");
                }
            }
        }

        Assert.True(problems.Count == 0, $"String columns without length: {string.Join(", ", problems)}");
    }

    [Fact]
    public void OpportunityAggregate_UsesTheCanonicalPrimaryKey()
    {
        var model = CreateModel();
        var opportunity = model.FindEntityType(typeof(PIQ.Domain.Models.OpportunityItem));

        Assert.NotNull(opportunity);
        Assert.Equal("OpportunityId", opportunity!.FindPrimaryKey()!.Properties.Single().Name);
        Assert.False(opportunity.FindPrimaryKey()!.Properties.Single().ValueGenerated.HasFlag(ValueGenerated.OnAdd));
    }

    [Fact]
    public void SecurityIdentity_HasOneAuthoritativeSymbolIndex()
    {
        var model = CreateModel();
        var identity = model.GetEntityTypes().Single(entityType => entityType.GetTableName() == "SecurityIdentities");

        var symbolIndex = identity.GetIndexes().SingleOrDefault(index =>
            index.Properties.Count == 1 && index.Properties[0].Name == "Symbol");

        Assert.NotNull(symbolIndex);
        Assert.True(symbolIndex!.IsUnique);
    }

    [Fact]
    public void MarketDataAndThesisRows_AreUniquePerOpportunity()
    {
        var model = CreateModel();

        var tradeBar = model.GetEntityTypes().Single(entityType => entityType.GetTableName() == "TradeBars");
        var tradeBarIndex = tradeBar.GetIndexes().SingleOrDefault(index =>
            index.IsUnique &&
            index.Properties.Any(property => property.Name == "TradingDate"));

        Assert.NotNull(tradeBarIndex);
        Assert.Contains(tradeBarIndex!.Properties, property => property.Name == "OpportunityId");

        var thesis = model.GetEntityTypes().Single(entityType => entityType.GetTableName() == "InvestmentTheses");
        Assert.Contains(thesis.GetIndexes(), index => index.IsUnique &&
            index.Properties.Any(property => property.Name == "OpportunityId"));
    }

    [Fact]
    public void CanonicalContracts_RemainFreeOfSurrogateKeys()
    {
        // DEC-006: shadow keys must not leak into the canonical PIQ 05 contracts.
        foreach (var type in typeof(PIQ.Domain.Models.OpportunityItem).Assembly.GetTypes())
        {
            if (type.Namespace != "PIQ.Domain.Models" || !type.IsClass)
            {
                continue;
            }

            var declaredProperties = type.GetProperties()
                .Where(property => property.DeclaringType == type)
                .Select(property => property.Name)
                .ToArray();

            Assert.DoesNotContain("Id", declaredProperties);
        }
    }

    private static IModel CreateModel()
    {
        var options = new DbContextOptionsBuilder<SqlServerDbContext>()
            .UseSqlServer(DesignTimeConnectionString)
            .Options;

        using var context = new SqlServerDbContext(options);

        return context.GetService<IDesignTimeModel>().Model;
    }
}
