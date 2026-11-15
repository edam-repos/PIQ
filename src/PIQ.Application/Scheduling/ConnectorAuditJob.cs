using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Weekly connector audit: re-reads every declared capability profile and records whether it still describes
/// something the platform can use — a category, at least one capability, a dataset, a feed and a quota that
/// is not self-contradictory. A profile that has drifted is reported as a failed heartbeat row rather than
/// discovered later as an empty category (PIQ 07 §3, §6).
/// </summary>
public sealed class ConnectorAuditJob
{
    private readonly IEnumerable<IConnectorProvider> _providers;
    private readonly SqlServerDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ConnectorAuditJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="providers">Every connector registered in the container.</param>
    /// <param name="db">Relational system of record, for the heartbeat rows.</param>
    /// <param name="timeProvider">Clock for the run timestamps.</param>
    /// <param name="logger">Logger for audit diagnostics.</param>
    public ConnectorAuditJob(
        IEnumerable<IConnectorProvider> providers,
        SqlServerDbContext db,
        TimeProvider timeProvider,
        ILogger<ConnectorAuditJob> logger)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _providers = providers;
        _db = db;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Runs one audit pass.</summary>
    /// <param name="jobId">Scheduler job identifier recorded in the heartbeat rows.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the audit found.</returns>
    public async Task<IngestionBatchResult> RunAsync(string jobId, CancellationToken cancellationToken = default)
    {
        var startedAt = _timeProvider.GetUtcNow();
        var failures = new List<string>();
        var runs = 0;

        foreach (var provider in _providers.Distinct())
        {
            var profile = provider.Profile;
            var problems = Audit(profile, provider.IsConfigured);

            foreach (var problem in problems)
            {
                failures.Add($"{profile.ProviderId}: {problem}");
            }

            _db.ConnectorIngestionRuns.Add(new ConnectorIngestionRun
            {
                RunId = Guid.NewGuid(),
                ProviderId = profile.ProviderId,
                Dataset = profile.Feed,
                Category = profile.Categories.FirstOrDefault(),
                JobId = jobId,
                StartedAt = startedAt,
                CompletedAt = _timeProvider.GetUtcNow(),
                ItemCount = profile.Datasets.Count,
                CanonicalRowsWritten = 0,
                SearchDocumentsWritten = 0,
                Outcome = problems.Count == 0 ? IngestionOutcome.Succeeded : IngestionOutcome.Failed,
                Detail = problems.Count == 0
                    ? null
                    : string.Join(" | ", problems),
            });

            runs++;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Connector audit completed: {ProviderCount} profiles checked, {ProblemCount} problems",
            runs,
            failures.Count);

        return new IngestionBatchResult(runs, 0, 0, failures);
    }

    private static List<string> Audit(ProviderCapabilityProfile profile, bool isConfigured)
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(profile.ProviderId))
        {
            problems.Add("the profile declares no provider identifier");
        }

        if (profile.Categories.Count == 0)
        {
            problems.Add("the profile declares no category");
        }

        if (profile.Capabilities == ProviderCapability.None)
        {
            problems.Add("the profile declares no capability");
        }

        if (profile.Datasets.Count == 0)
        {
            problems.Add("the profile declares no dataset");
        }

        if (string.IsNullOrWhiteSpace(profile.Feed))
        {
            problems.Add("the profile declares no feed for provenance");
        }

        if (string.IsNullOrWhiteSpace(profile.TermsVersion))
        {
            problems.Add("the profile declares no terms version for provenance");
        }

        if (profile.Quota.RequestsPerMinute < 0 || profile.Quota.RequestsPerDay < 0 || profile.Quota.RowsPerCall < 0)
        {
            problems.Add("the profile declares a negative quota");
        }

        if (!isConfigured)
        {
            problems.Add("the connector is registered but not configured; its categories are dark");
        }

        return problems;
    }
}
