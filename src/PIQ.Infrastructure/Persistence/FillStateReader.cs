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
            newestFiling is { } recorded ? new DateTimeOffset(DateTime.SpecifyKind(recorded, DateTimeKind.Utc)) : null,
            await ReadIneligibilityAsync(opportunityId, cancellationToken).ConfigureAwait(false));
    }
    /// <summary>
    /// Why a tracked row cannot be filled at all (<c>WAVE-3.55</c>, <c>WI-0238</c>): the platform's own fixture, or a symbol its providers say
    /// does not resolve. Only a **structural** refusal counts — "no quotes element", "does not list ticker" — never a rate limit or an outage,
    /// because those say "try again", not "this is not a security". The evidence is the latest recorded run's own refusal, quoted.
    /// </summary>
    private async Task<string?> ReadIneligibilityAsync(Guid opportunityId, CancellationToken cancellationToken)
    {
        var symbol = await sql.Opportunities
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => opportunity.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(symbol) && symbol.StartsWith("SMOKE-", StringComparison.OrdinalIgnoreCase))
        {
            return "the symbol is the platform's render fixture, not a security (DEC-118); the smoke and render gates own it.";
        }

        // A ticker carries no whitespace and is short. A row named like a headline ("SEC PRESS RELEASES") is a feed that was recorded as an
        // opportunity; filling it can only spend calls to be refused.
        if (!string.IsNullOrWhiteSpace(symbol) && (symbol.Any(char.IsWhiteSpace) || symbol.Length > 12))
        {
            return $"'{symbol}' is not a ticker: the symbol carries whitespace or is too long to be one.";
        }

        // An identity that resolved carries its exchange; an empty exchange with no recorded bar is a row the provider never resolved.
        var identity = await sql.Opportunities
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => new
            {
                opportunity.Identity.Exchange,
                opportunity.Identity.CompanyName,
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var barsExist = await sql.TradeBars
            .AnyAsync(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (identity is not null
            && string.IsNullOrWhiteSpace(identity.Exchange)
            && !barsExist)
        {
            return "the security identity never resolved (no exchange, no recorded bar); this row is not a fillable security.";
        }

        var latest = await sql.ConnectorIngestionRuns
            .Where(run => run.OpportunityId == opportunityId && run.Detail != null)
            .OrderByDescending(run => run.StartedAt)
            .Select(run => run.Detail)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(latest))
        {
            return null;
        }

        string[] structural =
        [
            "carries no quotes element",
            "does not list ticker",
            "no data found, symbol may be delisted",
            "no timeseries data",
        ];

        var refusal = structural.FirstOrDefault(
            marker => latest.Contains(marker, StringComparison.OrdinalIgnoreCase));

        return refusal is null
            ? null
            : $"the provider says the symbol does not resolve (\"{refusal}\"); this row is not a fillable security.";
    }
}
