using Hangfire;
using PIQ.Application.Scheduling;

namespace PIQ.WebAPI.Scheduling;

/// <summary>
/// The methods Hangfire actually invokes (<c>WAVE-3.30</c>, <c>WI-0160</c>, <c>DEC-155</c>). They exist so the multi-replica
/// guard can live with the scheduler instead of the application: <see cref="DisableConcurrentExecutionAttribute"/> is a Hangfire
/// concept, and the application's jobs must stay unaware of the host that runs them.
/// </summary>
/// <remarks>
/// Recurring jobs are identified by id, so every replica registering them writes the same six records — registration is
/// idempotent. Execution is what duplicates: with N Hangfire servers, N replicas can pick up the same due job. The attribute
/// makes Hangfire take a distributed lock in the SQL Server storage, so one run happens at a time across the whole deployment
/// (the lock expires after the timeout, never before a run finishes normally).
/// </remarks>
public sealed class PiqScheduledJobs
{
    /// <summary>How long a replica may hold a job before the lock is considered abandoned.</summary>
    public const int LockTimeoutSeconds = 600;

    private readonly MarketDataIngestionJob _marketData;
    private readonly NewsIngestionJob _news;
    private readonly EndOfDayIndexingJob _endOfDay;
    private readonly ConnectorAuditJob _connectorAudit;
    private readonly MemoryMaintenanceJob _memoryMaintenance;
    private readonly ThesisHealthRecalculationJob _thesisHealth;
    private readonly TierRefreshJob _tierRefresh;

    /// <summary>Creates the entry points.</summary>
    /// <param name="marketData">Hourly market data job.</param>
    /// <param name="news">Hourly news job.</param>
    /// <param name="endOfDay">Daily end-of-day indexing job.</param>
    /// <param name="connectorAudit">Weekly connector audit job.</param>
    /// <param name="memoryMaintenance">Monthly memory maintenance job.</param>
    /// <param name="thesisHealth">Weekly thesis health job.</param>
    /// <param name="tierRefresh">Scheduled refresh of every tracked ticker (WI-0213).</param>
    public PiqScheduledJobs(
        MarketDataIngestionJob marketData,
        NewsIngestionJob news,
        EndOfDayIndexingJob endOfDay,
        ConnectorAuditJob connectorAudit,
        MemoryMaintenanceJob memoryMaintenance,
        ThesisHealthRecalculationJob thesisHealth,
        TierRefreshJob tierRefresh)
    {
        ArgumentNullException.ThrowIfNull(marketData);
        ArgumentNullException.ThrowIfNull(news);
        ArgumentNullException.ThrowIfNull(endOfDay);
        ArgumentNullException.ThrowIfNull(connectorAudit);
        ArgumentNullException.ThrowIfNull(memoryMaintenance);
        ArgumentNullException.ThrowIfNull(thesisHealth);
        ArgumentNullException.ThrowIfNull(tierRefresh);

        _marketData = marketData;
        _news = news;
        _endOfDay = endOfDay;
        _connectorAudit = connectorAudit;
        _memoryMaintenance = memoryMaintenance;
        _thesisHealth = thesisHealth;
        _tierRefresh = tierRefresh;
    }

    /// <summary>Runs the hourly market data job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<IngestionBatchResult> RunMarketDataAsync(CancellationToken cancellationToken = default) =>
        _marketData.RunAsync(PiqRecurringJobIds.MarketDataHourly, cancellationToken);

    /// <summary>Runs the hourly news job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<IngestionBatchResult> RunNewsAsync(CancellationToken cancellationToken = default) =>
        _news.RunAsync(PiqRecurringJobIds.NewsHourly, cancellationToken);

    /// <summary>Runs the daily end-of-day indexing job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<IngestionBatchResult> RunEndOfDayAsync(CancellationToken cancellationToken = default) =>
        _endOfDay.RunAsync(PiqRecurringJobIds.EndOfDayIndexing, cancellationToken);

    /// <summary>Runs the weekly connector audit job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<IngestionBatchResult> RunConnectorAuditAsync(CancellationToken cancellationToken = default) =>
        _connectorAudit.RunAsync(PiqRecurringJobIds.ConnectorAuditWeekly, cancellationToken);

    /// <summary>Runs the monthly memory maintenance job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<IngestionBatchResult> RunMemoryMaintenanceAsync(CancellationToken cancellationToken = default) =>
        _memoryMaintenance.RunAsync(cancellationToken);

    /// <summary>Runs the weekly thesis health recalculation job.</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>The batch result.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<ThesisRecalculationBatchResult> RunThesisHealthAsync(CancellationToken cancellationToken = default) =>
        _thesisHealth.RunAsync(cancellationToken);

    /// <summary>Runs the scheduled refresh of every tracked ticker (WI-0213).</summary>
    /// <param name="cancellationToken">Cancellation token supplied by Hangfire.</param>
    /// <returns>What the run wrote and why it stopped.</returns>
    [DisableConcurrentExecution(LockTimeoutSeconds)]
    public Task<TierRefreshBatchResult> RunTierRefreshAsync(CancellationToken cancellationToken = default) =>
        _tierRefresh.RunAsync(cancellationToken);
}
