using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Hourly news refresh. Every configured news provider is polled; an aggregator that publishes several feeds
/// is polled once per feed so each payload keeps its own provenance and raw artifact (PIQ 07 §2, §5).
/// </summary>
public sealed class NewsIngestionJob
{
    private const int MaximumItemsPerCall = 50;
    private const int LookBackHours = 24;

    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NewsIngestionJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="registry">Capability router over the connectors.</param>
    /// <param name="ingestion">Single write path to the three sinks.</param>
    /// <param name="timeProvider">Clock for the collection window.</param>
    /// <param name="logger">Logger for job diagnostics.</param>
    public NewsIngestionJob(
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        TimeProvider timeProvider,
        ILogger<NewsIngestionJob> logger)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ingestion);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _registry = registry;
        _ingestion = ingestion;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Runs one news refresh.</summary>
    /// <param name="jobId">Scheduler job identifier recorded in provenance.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run achieved.</returns>
    public async Task<IngestionBatchResult> RunAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var providers = _registry.ResolveAll<INewsProvider>(DataCategory.News);

        if (providers.Count == 0)
        {
            _logger.LogWarning(
                "No configured news provider is registered; the hourly news refresh did nothing. " +
                "This is recorded, not assumed (PIQ 07 §2).");

            return IngestionBatchResult.Empty with { Failures = ["No news provider is configured."] };
        }

        var since = _timeProvider.GetUtcNow().AddHours(-LookBackHours);
        var runs = 0;
        var rows = 0;
        var facts = 0;
        var failures = new List<string>();

        foreach (var provider in providers)
        {
            var feeds = provider.Feeds;

            if (feeds.Count == 0)
            {
                var outcome = await IngestAsync(
                        provider,
                        new NewsRequest(Since: since, MaxItems: MaximumItemsPerCall),
                        jobId,
                        failures,
                        cancellationToken)
                    .ConfigureAwait(false);

                runs++;
                rows += outcome.Rows;
                facts += outcome.Facts;
                continue;
            }

            foreach (var feed in feeds)
            {
                var outcome = await IngestAsync(
                        provider,
                        new NewsRequest(Since: since, MaxItems: MaximumItemsPerCall, Feed: feed),
                        jobId,
                        failures,
                        cancellationToken)
                    .ConfigureAwait(false);

                runs++;
                rows += outcome.Rows;
                facts += outcome.Facts;
            }
        }

        _logger.LogInformation(
            "News refresh completed: {Runs} ingestion runs, {Rows} canonical rows, {Failures} failures",
            runs,
            rows,
            failures.Count);

        return new IngestionBatchResult(runs, rows, facts, failures);
    }

    private async Task<(int Rows, int Facts)> IngestAsync(
        INewsProvider provider,
        NewsRequest request,
        string jobId,
        List<string> failures,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await provider.GetNewsAsync(request, cancellationToken).ConfigureAwait(false);
            var result = await _ingestion
                .IngestAsync(new IngestionRequest(response, Guid.Empty, jobId), cancellationToken)
                .ConfigureAwait(false);

            return (result.CanonicalRowsInserted + result.CanonicalRowsUpdated, result.FactsRecorded);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failures.Add($"{provider.Profile.ProviderId}{(request.Feed is null ? string.Empty : $"/{request.Feed}")}: {exception.Message}");
            _logger.LogWarning(
                exception,
                "News collection failed for provider '{ProviderId}' feed '{Feed}'; continuing",
                provider.Profile.ProviderId,
                request.Feed ?? "(default)");

            return (0, 0);
        }
    }
}
