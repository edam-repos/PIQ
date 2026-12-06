using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// What one subscription tier permits a host to do with provider calls (<c>WAVE-3.29</c>, <c>DEC-154</c>): a daily and monthly
/// ceiling on refresh calls and the cadence a scheduler should use. The tier is a platform concept; the limits are policy, so
/// they live in configuration and are reported rather than assumed.
/// </summary>
/// <param name="Subscription">Tier the limits came from.</param>
/// <param name="IsDefaulted">Whether the tier was absent or unrecognised and the free defaults were applied.</param>
/// <param name="CallsPerDay">Refresh calls allowed in one day, or zero for no limit.</param>
/// <param name="CallsPerMonth">Refresh calls allowed in one month, or zero for no limit.</param>
/// <param name="Cadence">How often a scheduler should refresh under this tier.</param>
public sealed record RefreshPolicy(
    SubscriptionLevel Subscription,
    bool IsDefaulted,
    int CallsPerDay,
    int CallsPerMonth,
    TimeSpan Cadence);

/// <summary>
/// One budget window's usage (<c>DEC-154</c>): the calls already recorded, the ceiling, what remains, and when the window next
/// opens. A ceiling of zero means unlimited and reports <see cref="long.MaxValue"/> as remaining.
/// </summary>
/// <param name="WindowStart">First instant counted.</param>
/// <param name="NextWindowStart">When this window resets.</param>
/// <param name="Used">Calls recorded in the window.</param>
/// <param name="Limit">Ceiling the policy sets, or zero for unlimited.</param>
public sealed record RefreshBudget(DateTimeOffset WindowStart, DateTimeOffset NextWindowStart, long Used, int Limit)
{
    /// <summary>Calls still allowed in this window; <see cref="long.MaxValue"/> when unlimited.</summary>
    public long Remaining => Limit <= 0 ? long.MaxValue : Math.Max(0, Limit - Used);
}

/// <summary>
/// Whether a refresh may proceed now (<c>DEC-154</c>), with the policy that decided, both budgets, and the reason when it may
/// not. The reason names the tier, the ceiling and the next window, so a refusal is actionable rather than mysterious.
/// </summary>
/// <param name="Allowed">Whether the call may proceed.</param>
/// <param name="Reason">Why it may not, or <c>null</c> when it may.</param>
/// <param name="Policy">The policy in force.</param>
/// <param name="Day">Today's budget.</param>
/// <param name="Month">This month's budget.</param>
public sealed record RefreshDecision(bool Allowed, string? Reason, RefreshPolicy Policy, RefreshBudget Day, RefreshBudget Month);

/// <summary>
/// The refresh policy in force on this host (<c>WI-0212</c>, <c>DEC-154</c>): the tier's limits, the budget consumed so far, and
/// whether one more refresh of a given size is allowed. It exists because a free tier is a limit to design against, not an HTTP
/// 429 to discover.
/// </summary>
public interface IRefreshPolicy
{
    /// <summary>The policy in force.</summary>
    RefreshPolicy Current { get; }

    /// <summary>Reads the budgets and decides whether <paramref name="calls"/> more calls are allowed.</summary>
    /// <param name="calls">Calls the act needs (one for a refresh, one per year for a backfill).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decision, with both budgets.</returns>
    Task<RefreshDecision> DecideAsync(int calls, CancellationToken cancellationToken = default);
}
