using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IOpportunityBarRepository"/> (<c>WI-0099</c>). One indexed read per call:
/// the most recent <c>take</c> sessions by <c>TradingDate</c>, which the existing
/// <c>IX_TradeBars_OpportunityId_TradingDate</c> index serves, plus the count of everything recorded for the
/// opportunity so a page can say how much of the series it holds.
/// </summary>
public sealed class OpportunityBarRepository : IOpportunityBarRepository
{
    /// <summary>Upper bound on a single page, so a caller cannot ask the host to materialise an unbounded history.</summary>
    public const int MaximumPageSize = 2000;

    /// <summary>
    /// Upper bound on one full-history read (<c>WI-0130</c>). Six thousand recorded sessions is roughly twenty-four years
    /// of trading days, so a backtest over the platform's recorded history is never truncated inside a plausible window,
    /// and a corrupt table cannot make the host materialise it.
    /// </summary>
    public const int MaximumHistorySessions = 6000;

    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public OpportunityBarRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public Task<RecordedBarSeries?> ReadRecentAsync(
        Guid opportunityId,
        int take,
        CancellationToken cancellationToken = default) =>
        ReadAsync(opportunityId, Math.Clamp(take, 1, MaximumPageSize), cancellationToken);

    /// <inheritdoc />
    public Task<RecordedBarSeries?> ReadAllAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default) =>
        ReadAsync(opportunityId, MaximumHistorySessions, cancellationToken);

    /// <summary>
    /// Reads up to <paramref name="limit"/> recorded sessions, counted back from the latest, oldest first, plus the count
    /// of everything recorded so the caller can tell a bounded read from a short history.
    /// </summary>
    private async Task<RecordedBarSeries?> ReadAsync(
        Guid opportunityId,
        int limit,
        CancellationToken cancellationToken)
    {
        var opportunity = await _db.Opportunities
            .AsNoTracking()
            .Where(candidate => candidate.OpportunityId == opportunityId)
            .Select(candidate => candidate.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var total = await _db.TradeBars
            .AsNoTracking()
            .CountAsync(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        // Newest first so the limit keeps the sessions nearest today, then reversed: the caller reads a series from its
        // oldest point, and a limit applied to the oldest rows would show a chart that stops years ago.
        var page = await _db.TradeBars
            .AsNoTracking()
            .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId)
            .OrderByDescending(bar => bar.TradingDate)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        page.Reverse();

        return new RecordedBarSeries(opportunityId, opportunity, total, page);
    }
}
