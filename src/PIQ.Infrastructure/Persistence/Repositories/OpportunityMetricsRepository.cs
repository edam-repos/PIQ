using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IOpportunityMetricsRepository"/> (WI-0025). Every read is untracked and
/// scoped to one opportunity, and every collection is ordered by its natural key so the same recorded facts always
/// produce the same scores and the same evidence fingerprint.
/// </summary>
public sealed class OpportunityMetricsRepository : IOpportunityMetricsRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public OpportunityMetricsRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<OpportunityScoringSnapshot?> ReadScoringInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities
            .AsNoTracking()
            .Where(candidate => candidate.OpportunityId == opportunityId)
            .Select(candidate => new
            {
                candidate.OpportunityId,
                candidate.Identity.Symbol,
                KnowledgeArtifactCount = candidate.KnowledgeBase.Count,
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var market = await _db.MarketStatistics
            .AsNoTracking()
            .Where(snapshot => EF.Property<Guid>(snapshot, "OpportunityId") == opportunityId)
            .OrderByDescending(snapshot => EF.Property<Guid>(snapshot, "OpportunityId"))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var bars = await _db.TradeBars
            .AsNoTracking()
            .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId)
            .OrderBy(bar => bar.TradingDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var contracts = await _db.OptionContracts
            .AsNoTracking()
            .Where(contract => EF.Property<Guid>(contract, "OpportunityId") == opportunityId)
            .OrderBy(contract => contract.ContractId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var financials = await _db.FinancialPeriods
            .AsNoTracking()
            .Where(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId)
            .OrderBy(period => period.PeriodEndDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var events = await _db.CorporateEvents
            .AsNoTracking()
            .Where(recorded => EF.Property<Guid>(recorded, "OpportunityId") == opportunityId)
            .OrderBy(recorded => recorded.EventDate)
            .ThenBy(recorded => recorded.Title)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var news = await _db.NewsItems
            .AsNoTracking()
            .Where(item => EF.Property<Guid>(item, "OpportunityId") == opportunityId)
            .OrderBy(item => item.PublishedDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var performance = await _db.PerformanceRecords
            .AsNoTracking()
            .Where(record => EF.Property<Guid>(record, "OpportunityId") == opportunityId)
            .OrderBy(record => record.MeasurementDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var expectations = await _db.ExpectationRecords
            .AsNoTracking()
            .Where(record => EF.Property<Guid>(record, "OpportunityId") == opportunityId)
            .OrderBy(record => record.CreatedDate)
            .ThenBy(record => record.ExpectationType)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var thesis = await _db.Theses
            .AsNoTracking()
            .Include(candidate => candidate.Assumptions)
            .Include(candidate => candidate.Risks)
            .Include(candidate => candidate.Catalysts)
            .Where(candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return new OpportunityScoringSnapshot(
            opportunity.OpportunityId,
            opportunity.Symbol,
            market,
            bars,
            contracts,
            financials,
            events,
            news,
            performance,
            expectations,
            thesis,
            opportunity.KnowledgeArtifactCount);
    }

    /// <inheritdoc />
    public async Task<OpportunityItem?> FindForUpdateAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Opportunities
            .FirstOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OpportunityItem?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Opportunities
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OpportunityMetricAssessment> AddAssessmentAsync(
        OpportunityMetricAssessment assessment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        await _db.Set<OpportunityMetricAssessment>().AddAsync(assessment, cancellationToken).ConfigureAwait(false);

        return assessment;
    }

    /// <inheritdoc />
    public async Task<OpportunityMetricAssessment?> GetLatestAssessmentAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Set<OpportunityMetricAssessment>()
            .AsNoTracking()
            .Where(assessment => assessment.OpportunityId == opportunityId)
            .OrderByDescending(assessment => assessment.CalculatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OpportunityMetricAssessment>> GetAssessmentsAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(take, 1, 100);

        return await _db.Set<OpportunityMetricAssessment>()
            .AsNoTracking()
            .Where(assessment => assessment.OpportunityId == opportunityId)
            .OrderByDescending(assessment => assessment.CalculatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
