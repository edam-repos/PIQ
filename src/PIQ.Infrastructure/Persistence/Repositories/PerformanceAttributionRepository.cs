using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IPerformanceAttributionRepository"/> (WI-0027). Bars are read oldest first
/// so the decomposition always walks the window in the same direction, and the attribution is keyed by measurement
/// date so re-running it replaces the numbers instead of appending a second opinion.
/// </summary>
public sealed class PerformanceAttributionRepository : IPerformanceAttributionRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public PerformanceAttributionRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        _db = db;
    }

    /// <inheritdoc />
    public async Task<PerformanceAttributionInputs?> ReadInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities
            .AsNoTracking()
            .Where(candidate => candidate.OpportunityId == opportunityId)
            .Select(candidate => new { candidate.OpportunityId, candidate.Identity.Symbol })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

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

        return new PerformanceAttributionInputs(
            opportunity.OpportunityId,
            opportunity.Symbol,
            bars,
            contracts);
    }

    /// <inheritdoc />
    public async Task<PerformanceRecord?> FindAsync(
        Guid opportunityId,
        DateTime measurementDate,
        CancellationToken cancellationToken = default)
    {
        return await _db.PerformanceRecords
            .FirstOrDefaultAsync(
                record => EF.Property<Guid>(record, "OpportunityId") == opportunityId
                          && record.MeasurementDate == measurementDate,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public PerformanceRecord Add(Guid opportunityId, PerformanceRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        // Performance records carry a shadow key and no navigation on the aggregate (the WAVE-1.2 trap), so the link
        // is set on the entry rather than through a property.
        _db.PerformanceRecords.Add(record);
        _db.Entry(record).Property("OpportunityId").CurrentValue = opportunityId;

        return record;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PerformanceRecord>> GetHistoryAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(take, 1, 100);

        return await _db.PerformanceRecords
            .AsNoTracking()
            .Where(record => EF.Property<Guid>(record, "OpportunityId") == opportunityId)
            .OrderByDescending(record => record.MeasurementDate)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
