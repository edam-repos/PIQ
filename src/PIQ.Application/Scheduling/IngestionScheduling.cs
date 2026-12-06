using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Scheduling;

/// <summary>
/// What one scheduled ingestion run achieved, and what failed. A job never throws because one provider is
/// down: providers are isolated, and the run's counts are written to the heartbeat rows so a gap is visible
/// rather than inferred (PIQ 07 §2, §6).
/// </summary>
/// <param name="Runs">Ingestion runs completed.</param>
/// <param name="CanonicalRows">Canonical rows inserted or refreshed.</param>
/// <param name="Facts">Facts recorded against deterministic fingerprints.</param>
/// <param name="Failures">Human-readable failures; empty when every provider answered.</param>
public sealed record IngestionBatchResult(
    int Runs,
    int CanonicalRows,
    int Facts,
    IReadOnlyList<string> Failures)
{
    /// <summary>A batch that did nothing, which is itself a recorded fact.</summary>
    public static IngestionBatchResult Empty { get; } = new(0, 0, 0, []);
}

/// <summary>
/// Reads the symbols PIQ is actually tracking, so scheduled collection covers the platform's opportunities
/// rather than a hard-coded watch list. A contract, not a concrete reader, so a job's fan-out and its failure
/// isolation can be proven without a database (WI-0018).
/// </summary>
public interface ITrackedOpportunityReader
{
    /// <summary>Returns the tracked symbols, normalised to upper case, without duplicates.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The symbols of every canonical opportunity.</returns>
    Task<IReadOnlyList<string>> ReadSymbolsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads the symbols PIQ is actually tracking, from the canonical opportunity table.
/// </summary>
public sealed class TrackedOpportunityReader : ITrackedOpportunityReader
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the reader.</summary>
    /// <param name="db">Relational system of record.</param>
    public TrackedOpportunityReader(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReadSymbolsAsync(CancellationToken cancellationToken = default)
    {
        // WAVE-3.21 (DEC-146): an archived ticker is not tracked, so every job that fans out from this reader — market
        // data, end-of-day indexing and news — stops polling it. That is what makes archive mean "stop tracking" rather
        // than "hide from the list". The predicate is shared with the memory maintenance job.
        var symbols = await _db.Opportunities
            .AsNoTracking()
            .Tracked()
            .Select(opportunity => opportunity.Identity.Symbol)
            .Where(symbol => symbol != null && symbol != string.Empty)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return symbols
            .Select(symbol => symbol.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(symbol => symbol, StringComparer.Ordinal)
            .ToArray();
    }
}

/// <summary>Identifiers and schedules of the platform's recurring jobs (WI-0018).</summary>
public static class PiqRecurringJobIds
{
    /// <summary>Hourly market data refresh (quotes, profiles and a short bar backfill).</summary>
    public const string MarketDataHourly = "piq-market-data-hourly";

    /// <summary>Hourly news refresh across every configured news provider.</summary>
    public const string NewsHourly = "piq-news-hourly";

    /// <summary>Daily end-of-day indexing: bars, statements, segments and filings.</summary>
    public const string EndOfDayIndexing = "piq-eod-indexing-daily";

    /// <summary>Weekly connector audit over the declared capability profiles.</summary>
    public const string ConnectorAuditWeekly = "piq-connector-audit-weekly";

    /// <summary>Monthly digital-memory maintenance: projection rebuild and retention pruning.</summary>
    public const string MemoryMaintenanceMonthly = "piq-memory-maintenance-monthly";

    /// <summary>
    /// Weekly thesis health recalculation: reassesses theses whose assumption evidence moved since their last
    /// assessment, and keeps the human-review flag current (WI-0075).
    /// </summary>
    public const string ThesisHealthWeekly = "piq-thesis-health-weekly";

    /// <summary>
    /// Scheduled refresh of every tracked ticker on the cadence the subscription prescribes (WI-0213, DEC-156).
    /// </summary>
    public const string TierRefresh = "piq-tier-refresh";

    /// <summary>Every recurring job id, in registration order (used by the startup line and the operator trigger).</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        MarketDataHourly,
        NewsHourly,
        EndOfDayIndexing,
        ConnectorAuditWeekly,
        MemoryMaintenanceMonthly,
        ThesisHealthWeekly,
        TierRefresh,
    ];
}
