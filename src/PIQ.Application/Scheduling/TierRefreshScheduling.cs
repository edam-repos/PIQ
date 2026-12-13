using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PIQ.Application.Opportunities;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Scheduling;

/// <summary>
/// One tracked ticker and its identifier (<c>WAVE-3.31</c>, <c>WI-0213</c>): the scheduled refresh needs the opportunity, not
/// just the symbol, because the refresh writes against the canonical identifier.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
public sealed record TrackedTicker(Guid OpportunityId, string Symbol);

/// <summary>
/// Reads the identifiers the scheduled refresh fans out over (<c>DEC-156</c>). A contract, so the job's fan-out is proved
/// without a database.
/// </summary>
public interface ITrackedTickerReader
{
    /// <summary>Returns every tracked ticker, ordered by symbol.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tracked opportunities.</returns>
    Task<IReadOnlyList<TrackedTicker>> ReadTickersAsync(CancellationToken cancellationToken = default, Guid? groupId = null);
}

/// <summary>Reads the tracked tickers from the canonical opportunity table, applying the shared archive predicate.</summary>
public sealed class TrackedTickerReader : ITrackedTickerReader
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the reader.</summary>
    /// <param name="db">Relational system of record.</param>
    public TrackedTickerReader(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrackedTicker>> ReadTickersAsync(CancellationToken cancellationToken = default, Guid? groupId = null)
    {
        // The same predicate the other jobs use (DEC-146): an archived ticker is not refreshed by a schedule.
        // WAVE-4.16 (WI-0283): a group scopes what a schedule spends, so the reader every consumer shares filters here
        // rather than each caller filtering afterwards.
        var scoped = groupId is { } group
            ? _db.Opportunities.Where(opportunity => _db.TickerGroupMembers
                .Any(member => member.GroupId == group && member.OpportunityId == opportunity.OpportunityId))
            : _db.Opportunities;

        var tickers = await scoped
            .AsNoTracking()
            .Tracked()
            .Select(opportunity => new { opportunity.OpportunityId, Symbol = opportunity.Identity.Symbol })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return tickers
            .Where(ticker => !string.IsNullOrWhiteSpace(ticker.Symbol))
            .Select(ticker => new TrackedTicker(ticker.OpportunityId, ticker.Symbol!.Trim().ToUpperInvariant()))
            .OrderBy(ticker => ticker.Symbol, StringComparer.Ordinal)
            .ToArray();
    }
}

/// <summary>
/// Turns a cadence into a Hangfire cron expression (<c>DEC-156</c>), so the tier's cadence and the schedule cannot disagree.
/// </summary>
public static class RefreshCadence
{
    /// <summary>Hour the daily refresh runs at, UTC.</summary>
    public const int DailyHour = 6;

    /// <summary>
    /// The cron a cadence implies: daily at <see cref="DailyHour"/> for a day or more, every N hours for a sub-day cadence, and
    /// every N minutes (never below five) for a sub-hour one.
    /// </summary>
    /// <param name="cadence">Cadence the policy prescribes.</param>
    /// <returns>A five-field cron expression.</returns>
    public static string Cron(TimeSpan cadence)
    {
        if (cadence >= TimeSpan.FromDays(1))
        {
            return $"0 {DailyHour} * * *";
        }

        if (cadence >= TimeSpan.FromHours(1))
        {
            var hours = Math.Clamp((int)Math.Round(cadence.TotalHours), 1, 23);

            return $"0 */{hours} * * *";
        }

        var minutes = Math.Clamp((int)Math.Round(cadence.TotalMinutes), 5, 59);

        return $"*/{minutes} * * * *";
    }
}

/// <summary>
/// What one scheduled refresh achieved (<c>DEC-156</c>): how many tickers it refreshed, the rows they wrote, and the reasons it
/// stopped early — a spent budget is the expected one.
/// </summary>
/// <param name="Tickers">Tickers the run considered.</param>
/// <param name="Refreshed">Tickers the platform actually refreshed.</param>
/// <param name="Rows">Canonical rows written across every source.</param>
/// <param name="Failures">Human-readable reasons the run stopped or skipped a ticker.</param>
public sealed record TierRefreshBatchResult(
    int Tickers,
    int Refreshed,
    int Rows,
    IReadOnlyList<string> Failures)
{
    /// <summary>A run that did nothing, which is itself a recorded fact.</summary>
    public static TierRefreshBatchResult Empty { get; } = new(0, 0, 0, []);
}

/// <summary>
/// The scheduled refresh (<c>WI-0213</c>, <c>DEC-156</c>): refreshes every tracked ticker once, in symbol order, under the
/// subscription's budget. It is the link between <c>DEC-154</c>'s cadence and an unattended platform — the scheduler runs it on
/// the cron the tier prescribes, and the budget still decides how many calls actually leave the host.
/// </summary>
public sealed class TierRefreshJob
{
    /// <summary>Job id recorded as the ingestion provenance of a scheduled refresh.</summary>
    public const string JobId = "scheduler:tier-refresh";

    private readonly ITrackedTickerReader _reader;
    private readonly IOpportunityRefreshService _refresh;
    private readonly IRefreshPolicy _policy;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TierRefreshJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="reader">Tracked tickers to refresh.</param>
    /// <param name="refresh">The refresh the route and the page also use.</param>
    /// <param name="policy">The tier budget that bounds the run.</param>
    /// <param name="timeProvider">Clock for the run's recorded instant.</param>
    /// <param name="logger">Logger for skipped tickers.</param>
    public TierRefreshJob(
        ITrackedTickerReader reader,
        IOpportunityRefreshService refresh,
        IRefreshPolicy policy,
        TimeProvider timeProvider,
        ILogger<TierRefreshJob> logger)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(refresh);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _reader = reader;
        _refresh = refresh;
        _policy = policy;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Refreshes the tracked tickers until the budget refuses or the list ends. A provider failure on one ticker does not stop
    /// the others (PIQ 07 §6): it is recorded and the run continues.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run wrote and why it stopped.</returns>
    public async Task<TierRefreshBatchResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var tickers = await _reader.ReadTickersAsync(cancellationToken).ConfigureAwait(false);
        var failures = new List<string>();
        var refreshed = 0;
        var rows = 0;

        foreach (var ticker in tickers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var decision = await _policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);

            if (!decision.Allowed)
            {
                failures.Add(decision.Reason ?? "the refresh budget is spent.");
                break;
            }

            try
            {
                // The refresh itself consults the budget too, so a refusal is reported in the same vocabulary.
                var result = await _refresh
                    .RefreshAsync(ticker.OpportunityId, JobId, cancellationToken)
                    .ConfigureAwait(false);

                if (result is null)
                {
                    failures.Add($"{ticker.Symbol} is no longer recorded.");
                    continue;
                }

                refreshed++;
                rows += result.ProfileRows + result.StatisticsRows + result.BarRows + result.StatementRows + result.SegmentRows + result.NewsRows;

                foreach (var refusal in result.Refused)
                {
                    failures.Add($"{ticker.Symbol}: {refusal}");
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Scheduled refresh of {Symbol} failed", ticker.Symbol);
                failures.Add($"{ticker.Symbol} was refused: {exception.Message}");
            }
        }

        _logger.LogInformation(
            "Scheduled refresh at {Instant}: {Refreshed} of {Tickers} tickers, {Rows} rows, {Failures} refusals",
            _timeProvider.GetUtcNow(),
            refreshed,
            tickers.Count,
            rows,
            failures.Count);

        return new TierRefreshBatchResult(tickers.Count, refreshed, rows, failures);
    }
}
