using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Connectors;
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

    /// <summary>The analyst's ticker groups (WAVE-4.15, WI-0270).</summary>
    public DbSet<TickerGroup> TickerGroups => Set<TickerGroup>();

    /// <summary>Each main panel's recorded state (WAVE-4.17, WI-0274).</summary>
    public DbSet<PanelRegistration> PanelRegistrations => Set<PanelRegistration>();

    /// <summary>The analyst's authored valuation parameters, one row per version (WAVE-4.3, WI-0243).</summary>
    public DbSet<ValuationAssumptionSet> ValuationAssumptionSets => Set<ValuationAssumptionSet>();

    /// <summary>The authored Bear, Base and Bull scenarios of those sets.</summary>
    public DbSet<ValuationScenario> ValuationScenarios => Set<ValuationScenario>();

    /// <summary>The authored peer references of those sets (WI-0261).</summary>
    public DbSet<ValuationPeerReference> ValuationPeerReferences => Set<ValuationPeerReference>();

    /// <summary>Recorded spectra: one row per computed assessment, immutable once written (WAVE-4.5, WI-0249).</summary>
    public DbSet<ValuationAssessment> ValuationAssessments => Set<ValuationAssessment>();

    /// <summary>Recorded staged plans — a tranche ladder or an instalment schedule, never an order (WAVE-4.6).</summary>
    public DbSet<ValuationExecutionPlan> ValuationExecutionPlans => Set<ValuationExecutionPlan>();

    /// <summary>The membership of tracked tickers in those groups.</summary>
    public DbSet<TickerGroupMember> TickerGroupMembers => Set<TickerGroupMember>();

    /// <summary>Living investment theses (one per opportunity).</summary>
    public DbSet<InvestmentThesis> Theses => Set<InvestmentThesis>();

    /// <summary>Thesis lifecycle audit trail: one row per recorded transition (WI-0022).</summary>
    public DbSet<ThesisLifecycleTransition> ThesisLifecycleTransitions => Set<ThesisLifecycleTransition>();

    /// <summary>Thesis health assessment history (WI-0023).</summary>
    public DbSet<ThesisHealthAssessment> ThesisHealthAssessments => Set<ThesisHealthAssessment>();

    /// <summary>Thesis content revision trail: one row per authoring change (WI-0078).</summary>
    public DbSet<ThesisContentRevision> ThesisContentRevisions => Set<ThesisContentRevision>();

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

    /// <summary>Applied MOIF weight contracts (WAVE-6.3, WI-0323).</summary>
    public DbSet<ScoringWeightProfile> ScoringWeightProfiles => Set<ScoringWeightProfile>();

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

    /// <summary>Heartbeat rows for provider collection runs (PIQ 07 §2).</summary>
    public DbSet<ConnectorIngestionRun> ConnectorIngestionRuns => Set<ConnectorIngestionRun>();

    /// <summary>Fact-level provenance and idempotency rows (PIQ 07 §5.2).</summary>
    public DbSet<ConnectorIngestionRecord> ConnectorIngestionRecords => Set<ConnectorIngestionRecord>();

    /// <summary>Recorded composite intelligence assessments (WI-0025).</summary>
    public DbSet<OpportunityMetricAssessment> OpportunityMetricAssessments =>
        Set<OpportunityMetricAssessment>();

    /// <summary>Recorded expectation-governance and scenario assessments (WI-0026).</summary>
    public DbSet<ExpectationScenarioAssessment> ExpectationScenarioAssessments =>
        Set<ExpectationScenarioAssessment>();

    /// <summary>Recorded event recalibrations (WI-0029).</summary>
    public DbSet<EventRecalibration> EventRecalibrations => Set<EventRecalibration>();

    /// <summary>Visible notifications raised by recalibrations (WI-0029).</summary>
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SqlServerDbContext).Assembly);
    }
}

