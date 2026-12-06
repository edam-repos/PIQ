namespace PIQ.Domain.Interfaces;

/// <summary>
/// A cross-process lock the scheduler takes before a job runs (<c>WAVE-3.35</c>, <c>WI-0217</c>, <c>DEC-160</c>). Hangfire's own
/// per-job attribute did not serialise two replicas (the probe in <c>WAVE-3.34</c> showed a ~1.5 s overlap), so the platform asks
/// the database it already owns for an application lock instead: a session-scoped lock on the system of record, held for the run
/// and released when the run ends.
/// </summary>
public interface ISchedulerJobLock
{
    /// <summary>
    /// Tries to take the lock for one job, without waiting.
    /// </summary>
    /// <param name="resource">Job identifier the lock names.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A handle that releases the lock when disposed, or <c>null</c> when another replica holds it.</returns>
    Task<IAsyncDisposable?> TryAcquireAsync(string resource, CancellationToken cancellationToken = default);
}
