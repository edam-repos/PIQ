using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IExpectationGovernanceRepository"/> (WI-0026). Every read is untracked and
/// scoped to one opportunity, and the expectation rows are ordered by their recorded facts so the same record always
/// produces the same anchor, dispersion and evidence fingerprint.
/// </summary>
public sealed class ExpectationGovernanceRepository : IExpectationGovernanceRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public ExpectationGovernanceRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<ExpectationGovernanceSnapshot?> ReadAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        // The expectation table carries a shadow opportunity key and no navigation on the aggregate, so the scope is
        // expressed on the entry exactly as the metrics repository does it.
        var expectations = await _db.ExpectationRecords
            .AsNoTracking()
            .Where(record => EF.Property<Guid>(record, "OpportunityId") == opportunityId)
            .OrderBy(record => record.CreatedDate)
            .ThenBy(record => record.ExpectationType)
            .ThenBy(record => record.ExpectedValue)
            .ThenBy(record => record.ActualValue)
            .ThenBy(record => record.Status)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var latest = await _db.Set<ExpectationScenarioAssessment>()
            .AsNoTracking()
            .Where(assessment => assessment.OpportunityId == opportunityId)
            .OrderByDescending(assessment => assessment.CalculatedAt)
            .ThenByDescending(assessment => assessment.AssessmentId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return new ExpectationGovernanceSnapshot(
            opportunity.OpportunityId,
            opportunity.Identity.Symbol,
            opportunity.Metrics.ConfidenceScore,
            opportunity.Metrics.PredictabilityScore,
            expectations,
            latest);
    }

    /// <inheritdoc />
    public async Task<ExpectationScenarioAssessment> AddAssessmentAsync(
        ExpectationScenarioAssessment assessment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        await _db.Set<ExpectationScenarioAssessment>().AddAsync(assessment, cancellationToken).ConfigureAwait(false);

        return assessment;
    }

    /// <inheritdoc />
    public async Task<ExpectationRecord> AddExpectationAsync(
        Guid opportunityId,
        ExpectationRecord record,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        await _db.ExpectationRecords.AddAsync(record, cancellationToken).ConfigureAwait(false);

        // The owner is a shadow foreign key: the aggregate exposes no navigation for this table, so the key is set on
        // the entry rather than through a relationship the model cannot express.
        _db.Entry(record).Property<Guid>("OpportunityId").CurrentValue = opportunityId;

        return record;
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
