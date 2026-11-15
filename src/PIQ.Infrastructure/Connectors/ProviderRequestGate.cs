using System.Collections.Concurrent;
using PIQ.Domain.Connectors;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Enforces a provider's declared request quota before a call leaves the process, so a free tier is
/// respected by design rather than discovered as an HTTP 429 (PIQ 07 §6). The window is sliding: the
/// limiter remembers the instant of every request inside the last minute.
/// </summary>
public sealed class ProviderRequestGate
{
    private readonly ConcurrentDictionary<string, Window> _windows = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the gate.</summary>
    /// <param name="timeProvider">Clock used for the sliding window; injectable for tests.</param>
    public ProviderRequestGate(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Waits until the provider's per-minute quota admits one more request.
    /// </summary>
    /// <param name="profile">Provider profile carrying the quota.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The instant the caller may issue the request.</returns>
    public async Task<DateTimeOffset> WaitAsync(
        ProviderCapabilityProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.Quota.RequestsPerMinute <= 0)
        {
            return _timeProvider.GetUtcNow();
        }

        var window = _windows.GetOrAdd(profile.ProviderId, _ => new Window());
        var limit = profile.Quota.RequestsPerMinute;

        while (true)
        {
            TimeSpan delay;

            await window.Gate.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                var now = _timeProvider.GetUtcNow();
                window.Prune(now);

                if (window.Instants.Count < limit)
                {
                    window.Instants.Enqueue(now);
                    return now;
                }

                delay = window.Instants.Peek() + TimeSpan.FromMinutes(1) - now;
            }
            finally
            {
                window.Gate.Release();
            }

            if (delay < TimeSpan.FromMilliseconds(1))
            {
                delay = TimeSpan.FromMilliseconds(1);
            }

            await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed class Window
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public Queue<DateTimeOffset> Instants { get; } = new();

        public void Prune(DateTimeOffset now)
        {
            var horizon = now - TimeSpan.FromMinutes(1);

            while (Instants.Count > 0 && Instants.Peek() <= horizon)
            {
                Instants.Dequeue();
            }
        }
    }
}
