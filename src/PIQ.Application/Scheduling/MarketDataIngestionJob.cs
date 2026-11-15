using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Hourly market-data refresh: a quote snapshot and (first time) the security identity for every tracked
/// symbol, plus a short end-of-day backfill so a missed window is repaired on the next run (PIQ 07 §2).
/// The provider is chosen by capability, never by name.
/// </summary>
public sealed class MarketDataIngestionJob
{
    private const int BackfillTradingDays = 7;

    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly ITrackedOpportunityReader _trackedOpportunities;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MarketDataIngestionJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="registry">Capability router over the connectors.</param>
    /// <param name="ingestion">Single write path to the three sinks.</param>
    /// <param name="trackedOpportunities">Reader for the symbols PIQ tracks.</param>
    /// <param name="timeProvider">Clock for the collection window and job identifiers.</param>
    /// <param name="logger">Logger for job diagnostics.</param>
    public MarketDataIngestionJob(
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        ITrackedOpportunityReader trackedOpportunities,
        TimeProvider timeProvider,
        ILogger<MarketDataIngestionJob> logger)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ingestion);
        ArgumentNullException.ThrowIfNull(trackedOpportunities);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _registry = registry;
        _ingestion = ingestion;
        _trackedOpportunities = trackedOpportunities;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Runs one refresh.</summary>
    /// <param name="jobId">Scheduler job identifier recorded in provenance.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run achieved.</returns>
    public async Task<IngestionBatchResult> RunAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var provider = _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Delayed)
                       ?? _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.RealTime);

        if (provider is null)
        {
            _logger.LogWarning(
                "No configured market-data provider declares quote capability; the hourly market refresh did nothing. " +
                "This is recorded, not assumed (PIQ 07 §2).");

            return IngestionBatchResult.Empty with { Failures = ["No market-data provider is configured."] };
        }

        var symbols = await _trackedOpportunities.ReadSymbolsAsync(cancellationToken).ConfigureAwait(false);

        if (symbols.Count == 0)
        {
            _logger.LogInformation("No canonical opportunity is tracked yet; the market refresh had nothing to collect.");
            return IngestionBatchResult.Empty;
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var from = today.AddDays(-BackfillTradingDays);
        var runs = 0;
        var rows = 0;
        var facts = 0;
        var failures = new List<string>();

        foreach (var symbol in symbols)
        {
            var lookup = new SecurityLookup(symbol);

            var identity = await IngestAsync(
                    () => provider.GetSecurityIdentityAsync(lookup, cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            var statistics = await IngestAsync(
                    () => provider.GetMarketStatisticsAsync(lookup, cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            runs += 2;
            rows += identity.Rows + statistics.Rows;
            facts += identity.Facts + statistics.Facts;

            if (!provider.Profile.Supports(ProviderCapability.Adjusted))
            {
                continue;
            }

            var bars = await IngestAsync(
                    () => provider.GetDailyBarsAsync(new TradeBarRequest(lookup, from, today), cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            runs++;
            rows += bars.Rows;
            facts += bars.Facts;
        }

        _logger.LogInformation(
            "Market refresh completed for {SymbolCount} symbols: {Runs} ingestion runs, {Rows} canonical rows, {Failures} failures",
            symbols.Count,
            runs,
            rows,
            failures.Count);

        return new IngestionBatchResult(runs, rows, facts, failures);
    }

    private async Task<(int Rows, int Facts)> IngestAsync(
        Func<Task<ProviderResponse>> fetch,
        string jobId,
        string symbol,
        List<string> failures,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await fetch().ConfigureAwait(false);
            var result = await _ingestion
                .IngestAsync(new IngestionRequest(response, Guid.Empty, jobId), cancellationToken)
                .ConfigureAwait(false);

            return (result.CanonicalRowsInserted + result.CanonicalRowsUpdated, result.FactsRecorded);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // One symbol's provider failure must not stop the batch; it is recorded and the run continues
            // (PIQ 07 §6).
            failures.Add($"{symbol}: {exception.Message}");
            _logger.LogWarning(exception, "Market data collection failed for '{Symbol}'; continuing", symbol);

            return (0, 0);
        }
    }
}
