using System.Globalization;
using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.MarketData;

/// <summary>
/// The plan a bulk history read publishes before it spends anything (<c>WAVE-5.2</c>, <c>WI-0297</c>): the windows and the count,
/// with one sentence a reader can act on.
/// </summary>
/// <param name="Plan">The windows, the ticker count, the year span and the request count.</param>
/// <param name="Summary">What the plan is, in the platform's words.</param>
public sealed record BulkHistoryPlanRead(BulkHistoryPlan Plan, string Summary);

/// <summary>One window of a bulk run (<c>WAVE-5.2</c>, <c>WI-0297</c>): what it wrote, or why it failed.</summary>
/// <param name="Symbol">Ticker the window belongs to.</param>
/// <param name="Year">The calendar year it covered.</param>
/// <param name="Outcome"><c>written</c> or <c>failed</c>.</param>
/// <param name="Inserted">Canonical rows created.</param>
/// <param name="Updated">Canonical rows refreshed from the same natural key.</param>
/// <param name="Problem">Why the window failed, or <c>null</c>.</param>
public sealed record BulkHistoryWindowResult(
    string Symbol,
    int Year,
    string Outcome,
    int Inserted,
    int Updated,
    string? Problem);

/// <summary>What one bulk run did (<c>WAVE-5.2</c>, <c>WI-0297</c>): every window, and the totals.</summary>
/// <param name="Tickers">Tracked tickers covered.</param>
/// <param name="Years">Calendar years covered.</param>
/// <param name="Requests">Requests made.</param>
/// <param name="Succeeded">Windows that wrote.</param>
/// <param name="Failed">Windows that failed.</param>
/// <param name="Inserted">Canonical rows created across the run.</param>
/// <param name="Updated">Rows refreshed across the run.</param>
/// <param name="Windows">One result per window, in the plan's order.</param>
/// <param name="Summary">What the run wrote, in one sentence.</param>
public sealed record BulkHistoryReport(
    int Tickers,
    int Years,
    int Requests,
    int Succeeded,
    int Failed,
    int Inserted,
    int Updated,
    IReadOnlyList<BulkHistoryWindowResult> Windows,
    string Summary);

/// <summary>The answer to one bulk run (<c>WAVE-5.2</c>): the report, or the status and sentence that refused it.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Report">The report after a run.</param>
/// <param name="Problem">Why nothing ran, when nothing did.</param>
public sealed record BulkHistoryResult(int StatusCode, BulkHistoryReport? Report, string? Problem);

/// <summary>Plans and runs a bulk historical EOD read (<c>WAVE-5.2</c>, <c>WI-0297</c>, <c>DEC-189</c>).</summary>
public interface IBulkHistoryService
{
    /// <summary>Plans the windows for the tracked tickers, without calling a provider.</summary>
    /// <param name="years">Calendar years to cover.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plan and the sentence that describes it.</returns>
    Task<BulkHistoryPlanRead> PlanAsync(int years, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the plan through the provider and the one ingestion path. A run over its request ceiling is refused before the first
    /// request; a window that fails names its reason and the run continues.
    /// </summary>
    /// <param name="years">Calendar years to cover.</param>
    /// <param name="maximumRequests">Ceiling on the requests this run may make; <c>0</c> or less takes
    /// <see cref="BulkHistoryPlanner.DefaultMaximumRequests"/>.</param>
    /// <param name="fetch">
    /// How a window is fetched, or <c>null</c> to use the registered market-data provider. The seam exists so a test can prove the
    /// run against a seeded payload instead of a live provider.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The report, or the status and sentence that refused the run.</returns>
    Task<BulkHistoryResult> RunAsync(
        int years,
        int maximumRequests,
        Func<BulkHistoryWindow, CancellationToken, Task<ProviderResponse>>? fetch = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The bulk read (<c>WAVE-5.2</c>, <c>WI-0297</c>): it plans, states the cost, then writes through the existing connector and the
/// one ingestion path — no second write path, no provider chosen by hand, no request made before its count is reported
/// (<c>DEC-189</c>).
/// </summary>
public sealed class BulkHistoryService : IBulkHistoryService
{
    private readonly IOpportunityQueryService _opportunities;
    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">The tracked-ticker read.</param>
    /// <param name="registry">The capability router the market-data provider comes from.</param>
    /// <param name="ingestion">The single write path.</param>
    /// <param name="timeProvider">Clock for the plan's current year.</param>
    public BulkHistoryService(
        IOpportunityQueryService opportunities,
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ingestion);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _opportunities = opportunities;
        _registry = registry;
        _ingestion = ingestion;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<BulkHistoryPlanRead> PlanAsync(int years, CancellationToken cancellationToken = default)
    {
        var tickers = await TickersAsync(cancellationToken).ConfigureAwait(false);
        var plan = BulkHistoryPlanner.Plan(tickers, years, Today());

        return new(plan, BulkHistoryPlanner.Describe(plan));
    }

    /// <inheritdoc />
    public async Task<BulkHistoryResult> RunAsync(
        int years,
        int maximumRequests,
        Func<BulkHistoryWindow, CancellationToken, Task<ProviderResponse>>? fetch = null,
        CancellationToken cancellationToken = default)
    {
        var tickers = await TickersAsync(cancellationToken).ConfigureAwait(false);
        var plan = BulkHistoryPlanner.Plan(tickers, years, Today());
        var ceiling = maximumRequests <= 0 ? BulkHistoryPlanner.DefaultMaximumRequests : maximumRequests;

        if (plan.IsEmpty)
        {
            return new(409, null, BulkHistoryPlanner.Describe(plan));
        }

        if (plan.Requests > ceiling)
        {
            return new(
                409,
                null,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The plan needs {plan.Requests} request(s) and this run may make {ceiling}: the cost is stated before it is spent, so the run is refused rather than half-done. Narrow the years, or raise the ceiling deliberately."));
        }

        var provider = fetch is null ? ResolveProvider() : null;

        if (fetch is null && provider is null)
        {
            return new(409, null, "No market-data provider can serve a daily-bar request on this host, so the run would make no request.");
        }

        var results = new List<BulkHistoryWindowResult>(plan.Requests);
        var inserted = 0;
        var updated = 0;
        var failed = 0;

        foreach (var window in plan.Windows)
        {
            try
            {
                var response = fetch is not null
                    ? await fetch(window, cancellationToken).ConfigureAwait(false)
                    : await provider!
                        .GetDailyBarsAsync(
                            new TradeBarRequest(new SecurityLookup(window.Symbol), window.From, window.To),
                            cancellationToken)
                        .ConfigureAwait(false);

                var written = await _ingestion
                    .IngestAsync(new IngestionRequest(response, window.OpportunityId, "bulk-history"), cancellationToken)
                    .ConfigureAwait(false);

                inserted += written.CanonicalRowsInserted;
                updated += written.CanonicalRowsUpdated;

                results.Add(new(window.Symbol, window.Year, "written", written.CanonicalRowsInserted, written.CanonicalRowsUpdated, null));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                results.Add(new(window.Symbol, window.Year, "failed", 0, 0, exception.Message));
            }
        }

        var report = new BulkHistoryReport(
            plan.Tickers,
            plan.Years,
            plan.Requests,
            plan.Requests - failed,
            failed,
            inserted,
            updated,
            results,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{plan.Requests} request(s) over {plan.Tickers} tracked ticker(s) and {plan.Years} year(s): {plan.Requests - failed} window(s) written, {failed} failed, {inserted} row(s) created and {updated} refreshed. A failed window names its reason and leaves the rest of the read intact."));

        return new(200, report, null);
    }

    private async Task<IReadOnlyList<(Guid OpportunityId, string Symbol)>> TickersAsync(CancellationToken cancellationToken)
    {
        var page = await _opportunities
            .ListAsync(new OpportunityQueryFilter(Take: OpportunityQueryFilter.MaxTake), cancellationToken)
            .ConfigureAwait(false);

        return page.Items
            .Select(summary => (summary.OpportunityId, summary.Symbol))
            .ToArray();
    }

    private IMarketDataProvider? ResolveProvider() =>
        _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Delayed)
        ?? _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.RealTime);

    private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
}
