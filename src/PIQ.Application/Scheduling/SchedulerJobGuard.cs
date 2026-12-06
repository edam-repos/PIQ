using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Runs a scheduled job only if this replica wins the cross-process lock (<c>WI-0217</c>, <c>DEC-160</c>). A replica that loses does
/// no work and says so in its result, which is the observable difference between "one replica ran it" and "two replicas overlapped
/// for a second and a half".
/// </summary>
public sealed class SchedulerJobGuard
{
    private readonly ISchedulerJobLock _lock;
    private readonly ILogger<SchedulerJobGuard> _logger;

    /// <summary>Creates the guard.</summary>
    /// <param name="lock">Cross-process lock over the system of record.</param>
    /// <param name="logger">Logger for a skipped run.</param>
    public SchedulerJobGuard(ISchedulerJobLock @lock, ILogger<SchedulerJobGuard> logger)
    {
        ArgumentNullException.ThrowIfNull(@lock);
        ArgumentNullException.ThrowIfNull(logger);

        _lock = @lock;
        _logger = logger;
    }

    /// <summary>Runs <paramref name="run"/> when the lock is won, or returns <paramref name="skipped"/> with the reason.</summary>
    /// <typeparam name="TResult">The job's result type.</typeparam>
    /// <param name="jobId">Job identifier the lock names.</param>
    /// <param name="run">The work to do.</param>
    /// <param name="skipped">Builds the result a losing replica returns.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The work's result, or the skipped result.</returns>
    public async Task<TResult> RunAsync<TResult>(
        string jobId,
        Func<Task<TResult>> run,
        Func<string, TResult> skipped,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(skipped);

        _logger.LogInformation(
            "Scheduled job '{JobId}' is entering the replica guard on this host (WI-0217, DEC-160)",
            jobId);

        await using var held = await _lock.TryAcquireAsync(jobId, cancellationToken).ConfigureAwait(false);

        if (held is null)
        {
            var reason = $"Another replica is running '{jobId}'; this replica skipped its run.";
            _logger.LogInformation(
                "Scheduled job '{JobId}' is already running on another replica; this replica skipped it (WI-0217, DEC-160)",
                jobId);

            return skipped(reason);
        }

        return await run().ConfigureAwait(false);
    }
}
