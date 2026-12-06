using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The refresh policy surface (<c>WI-0212</c>, <c>DEC-154</c>): which tier this host runs under, the calls it allows a day and a
/// month, what is already recorded and whether one more refresh would be admitted. It names no credential and no vendor.
/// </summary>
public static class RefreshPolicyEndpoints
{
    /// <summary>Maps <c>/api/refresh/policy</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqRefreshPolicyEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/refresh/policy", async (IRefreshPolicy policy, CancellationToken cancellationToken) =>
            {
                var decision = await policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);
                var current = decision.Policy;
                var reason = decision.Reason;

                return Results.Ok(new RefreshPolicyModel(
                    current.Subscription.ToString(),
                    current.IsDefaulted,
                    current.CallsPerDay,
                    current.CallsPerMonth,
                    current.Cadence.TotalHours,
                    decision.Day.Used,
                    decision.Day.Remaining == long.MaxValue ? -1 : decision.Day.Remaining,
                    decision.Month.Used,
                    decision.Month.Remaining == long.MaxValue ? -1 : decision.Month.Remaining,
                    decision.Day.NextWindowStart,
                    decision.Month.NextWindowStart,
                    decision.Allowed,
                    reason));
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ReadRefreshPolicy")
            .WithSummary(
                "Reports the subscription tier in force, the refresh calls it allows a day and a month, what is recorded in the " +
                "current windows and whether one more refresh would be admitted. Requires the Opportunity.Read capability.");

        return app;
    }
}

/// <summary>What the refresh policy read returns (<c>DEC-154</c>).</summary>
/// <param name="Subscription">Tier in force.</param>
/// <param name="IsDefaulted">Whether the tier was absent or unrecognised and the free defaults applied.</param>
/// <param name="CallsPerDay">Daily ceiling, or zero for unlimited.</param>
/// <param name="CallsPerMonth">Monthly ceiling, or zero for unlimited.</param>
/// <param name="CadenceHours">Cadence a scheduler should use.</param>
/// <param name="DayUsed">Calls recorded today.</param>
/// <param name="DayRemaining">Calls still allowed today, or -1 for unlimited.</param>
/// <param name="MonthUsed">Calls recorded this month.</param>
/// <param name="MonthRemaining">Calls still allowed this month, or -1 for unlimited.</param>
/// <param name="DayRenewsAt">When today's window resets.</param>
/// <param name="MonthRenewsAt">When this month's window resets.</param>
/// <param name="Allowed">Whether one more refresh would be admitted now.</param>
/// <param name="Reason">Why it would not, or <c>null</c>.</param>
public sealed record RefreshPolicyModel(
    string Subscription,
    bool IsDefaulted,
    int CallsPerDay,
    int CallsPerMonth,
    double CadenceHours,
    long DayUsed,
    long DayRemaining,
    long MonthUsed,
    long MonthRemaining,
    DateTimeOffset DayRenewsAt,
    DateTimeOffset MonthRenewsAt,
    bool Allowed,
    string? Reason);
