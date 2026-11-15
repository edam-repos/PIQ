using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IFinancialPerformanceRepository"/> (WI-0020). The rows are read
/// untracked and never written here: ingestion owns the write path, and a second writer for a reported fact
/// would let two numbers claim the same filing (DEC-030).
/// </summary>
public sealed class FinancialPerformanceRepository : IFinancialPerformanceRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public FinancialPerformanceRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FinancialPeriod>> GetPeriodsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FinancialPeriods
            .AsNoTracking()
            .Where(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId)
            .OrderBy(period => period.PeriodEndDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SegmentPerformance>> GetSegmentsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.SegmentPerformances
            .AsNoTracking()
            .Where(segment => EF.Property<Guid>(segment, "OpportunityId") == opportunityId)
            .OrderByDescending(segment => segment.Revenue)
            .ThenBy(segment => segment.SegmentName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<FinancialPeriod?> GetLatestPeriodAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.FinancialPeriods
            .AsNoTracking()
            .Where(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId)
            .OrderByDescending(period => period.PeriodEndDate)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
