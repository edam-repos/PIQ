using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Daily end-of-day indexing: bars for the recent window, statement periods and segment revenue from the
/// filing provider, and the filing index that gives both their context. Re-running is harmless — every fact
/// is fingerprinted, so unchanged payloads write nothing (PIQ 07 §5.2).
/// </summary>
public sealed class EndOfDayIndexingJob
{
    private const int BackfillTradingDays = 30;

    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly ITrackedOpportunityReader _trackedOpportunities;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EndOfDayIndexingJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="registry">Capability router over the connectors.</param>
    /// <param name="ingestion">Single write path to the three sinks.</param>
    /// <param name="trackedOpportunities">Reader for the symbols PIQ tracks.</param>
    /// <param name="timeProvider">Clock for the collection window.</param>
    /// <param name="logger">Logger for job diagnostics.</param>
    public EndOfDayIndexingJob(
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        ITrackedOpportunityReader trackedOpportunities,
        TimeProvider timeProvider,
        ILogger<EndOfDayIndexingJob> logger)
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

    /// <summary>Runs one end-of-day indexing pass.</summary>
    /// <param name="jobId">Scheduler job identifier recorded in provenance.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run achieved.</returns>
    public async Task<IngestionBatchResult> RunAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var symbols = await _trackedOpportunities.ReadSymbolsAsync(cancellationToken).ConfigureAwait(false);
        var marketProvider = _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Adjusted);
        var financialProvider = _registry
            .ResolveAll<IFinancialDataProvider>(DataCategory.FinancialStatements)
            .FirstOrDefault();

        if (marketProvider is null && financialProvider is null)
        {
            _logger.LogWarning("No configured provider serves end-of-day indexing; the job did nothing.");
            return IngestionBatchResult.Empty with { Failures = ["No end-of-day provider is configured."] };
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

            if (marketProvider is not null)
            {
                var bars = await IngestAsync(
                        () => marketProvider.GetDailyBarsAsync(new TradeBarRequest(lookup, from, today), cancellationToken),
                        jobId,
                        symbol,
                        failures,
                        cancellationToken)
                    .ConfigureAwait(false);

                runs++;
                rows += bars.Rows;
                facts += bars.Facts;
            }

            if (financialProvider is null)
            {
                continue;
            }

            var statementRequest = new FinancialStatementRequest(lookup, ["10-K", "10-Q"]);

            var statements = await IngestAsync(
                    () => financialProvider.GetFinancialStatementsAsync(statementRequest, cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            var segments = await IngestAsync(
                    () => financialProvider.GetSegmentPerformanceAsync(statementRequest, cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            var filings = await IngestAsync(
                    () => financialProvider.GetCorporateActionsAsync(
                        new CorporateActionRequest(lookup, today.AddDays(-90), today),
                        cancellationToken),
                    jobId,
                    symbol,
                    failures,
                    cancellationToken)
                .ConfigureAwait(false);

            runs += 3;
            rows += statements.Rows + segments.Rows + filings.Rows;
            facts += statements.Facts + segments.Facts + filings.Facts;
        }

        _logger.LogInformation(
            "End-of-day indexing completed for {SymbolCount} symbols: {Runs} ingestion runs, {Rows} canonical rows, {Failures} failures",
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
            failures.Add($"{symbol}: {exception.Message}");
            _logger.LogWarning(exception, "End-of-day collection failed for '{Symbol}'; continuing", symbol);

            return (0, 0);
        }
    }
}
