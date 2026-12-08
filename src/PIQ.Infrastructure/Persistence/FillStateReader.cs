using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Opportunities;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.Infrastructure.Search;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Reads the record''s state from the two stores the platform already writes (<c>WAVE-3.52</c>): the relational system of record for bars,
/// statements, segments and news, and the event metadata store for filings. Counts and timestamps only — a freshness check must not read a
/// dataset. The relational entities carry the opportunity as a shadow foreign key, so the read addresses it by name.
/// </summary>
public sealed class FillStateReader(
    SqlServerDbContext sql,
    PostgreSqlDbContext events) : IFillStateReader
{
    /// <inheritdoc />
    public async Task<FillDataState> ReadAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        var bars = sql.TradeBars.Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId);
        var barCount = await bars.CountAsync(cancellationToken).ConfigureAwait(false);
        var newestBar = barCount == 0
            ? (DateTime?)null
            : await bars.MaxAsync(bar => bar.TradingDate, cancellationToken).ConfigureAwait(false);

        var statementPeriods = await sql.FinancialPeriods
            .CountAsync(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        var segmentRows = await sql.SegmentPerformances
            .CountAsync(segment => EF.Property<Guid>(segment, "OpportunityId") == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        var newsRows = await sql.NewsItems
            .CountAsync(news => EF.Property<Guid>(news, "OpportunityId") == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        // A filing is recorded as a corporate event; the event store is the only place its capture time survives.
        var filings = events.EventMetadata
            .Where(entry => entry.OpportunityId == opportunityId && entry.EventType == nameof(CorporateEvent));

        var filingCount = await filings.CountAsync(cancellationToken).ConfigureAwait(false);
        var newestFiling = filingCount == 0
            ? (DateTime?)null
            : await filings.MaxAsync(entry => entry.CreatedAt, cancellationToken).ConfigureAwait(false);

        return new FillDataState(
            barCount,
            newestBar,
            statementPeriods,
            segmentRows,
            newsRows,
            filingCount,
            newestFiling is { } recorded ? new DateTimeOffset(DateTime.SpecifyKind(recorded, DateTimeKind.Utc)) : null);
    }
}
