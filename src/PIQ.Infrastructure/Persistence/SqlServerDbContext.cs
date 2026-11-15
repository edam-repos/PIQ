using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Relational system of record for the Canonical Opportunity Data Model
/// (PIQ 05, docs/project-specifications.md §4.1). Code-first EF Core 10 mappings live in
/// <c>Persistence/Configurations</c>.
/// </summary>
public class SqlServerDbContext : DbContext
{
    /// <summary>Creates the context.</summary>
    /// <param name="options">Context options carrying the SQL Server connection.</param>
    public SqlServerDbContext(DbContextOptions<SqlServerDbContext> options)
        : base(options)
    {
    }

    /// <summary>Canonical opportunity aggregate roots.</summary>
    public DbSet<OpportunityItem> Opportunities => Set<OpportunityItem>();

    /// <summary>Living investment theses (one per opportunity).</summary>
    public DbSet<InvestmentThesis> Theses => Set<InvestmentThesis>();

    /// <summary>Historical financial statement periods.</summary>
    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();

    /// <summary>Segment and product performance breakdowns.</summary>
    public DbSet<SegmentPerformance> SegmentPerformances => Set<SegmentPerformance>();

    /// <summary>Consensus, estimate and actual comparison periods.</summary>
    public DbSet<ConsensusPeriod> ConsensusPeriods => Set<ConsensusPeriod>();

    /// <summary>Earnings history, revisions and surprises.</summary>
    public DbSet<EarningsIntelligence> EarningsIntelligence => Set<EarningsIntelligence>();

    /// <summary>Market snapshot metrics.</summary>
    public DbSet<MarketStatistics> MarketStatistics => Set<MarketStatistics>();

    /// <summary>Daily market data.</summary>
    public DbSet<TradeBar> TradeBars => Set<TradeBar>();

    /// <summary>Options intelligence contracts.</summary>
    public DbSet<OptionContract> OptionContracts => Set<OptionContract>();

    /// <summary>Corporate, industry and macro events.</summary>
    public DbSet<CorporateEvent> CorporateEvents => Set<CorporateEvent>();

    /// <summary>News intelligence items.</summary>
    public DbSet<NewsItem> NewsItems => Set<NewsItem>();

    /// <summary>Performance attribution records.</summary>
    public DbSet<PerformanceRecord> PerformanceRecords => Set<PerformanceRecord>();

    /// <summary>Expectation governance records.</summary>
    public DbSet<ExpectationRecord> ExpectationRecords => Set<ExpectationRecord>();

    /// <summary>Knowledge artifacts and digital investment memory records.</summary>
    public DbSet<KnowledgeArtifact> KnowledgeArtifacts => Set<KnowledgeArtifact>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SqlServerDbContext).Assembly);
    }
}
