using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;

namespace PIQ.Application.Opportunities;

/// <summary>What the schedule decided for one ticker (<c>WAVE-3.54</c>, <c>WI-0237</c>).</summary>
public enum FillScheduleDecision
{
    /// <summary>The ticker's fill fits the remaining budget and will run.</summary>
    Run,

    /// <summary>The budget ran out before this ticker; it is named, not attempted.</summary>
    Defer,

    /// <summary>The row is not a fillable security (fixture, or a symbol its providers say does not resolve).</summary>
    Excluded,
}

/// <summary>One ticker's place in the schedule.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="Need">Why it is this early in the order: a higher rank is filled first.</param>
/// <param name="Plan">The fill plan the ticker would follow.</param>
/// <param name="Decision">Whether the plan fits the budget.</param>
/// <param name="Reason">Why it is deferred, when it is.</param>
public sealed record FillScheduleEntry(
    Guid OpportunityId,
    string Symbol,
    int Need,
    FillPlan Plan,
    FillScheduleDecision Decision,
    string? Reason);

/// <summary>
/// What a tier-aware fill schedule would do across the tracked tickers (<c>WAVE-3.54</c>, <c>WI-0237</c>): the day's and month's remaining
/// calls are spent on the tickers that need them most, and everything after the budget runs out is named rather than attempted.
/// </summary>
/// <param name="Entries">The tickers, in the order they were considered.</param>
/// <param name="PlannedCost">Calls the schedule will spend.</param>
/// <param name="BudgetRemaining">Calls the tier still allowed when the schedule was made.</param>
/// <param name="RenewsAt">When the binding budget window next opens.</param>
public sealed record FillSchedule(
    IReadOnlyList<FillScheduleEntry> Entries,
    int PlannedCost,
    long BudgetRemaining,
    DateTimeOffset RenewsAt)
{
    /// <summary>Tickers the schedule will fill, which excludes the ones already current.</summary>
    public IReadOnlyList<FillScheduleEntry> Runs =>
        Entries.Where(entry => entry.Decision == FillScheduleDecision.Run && entry.Plan.PlannedCost > 0).ToArray();

    /// <summary>Tickers the budget cannot reach.</summary>
    public IReadOnlyList<FillScheduleEntry> Deferred =>
        Entries.Where(entry => entry.Decision == FillScheduleDecision.Defer).ToArray();

    /// <summary>Rows the schedule will not fill at all, and why.</summary>
    public IReadOnlyList<FillScheduleEntry> Excluded =>
        Entries.Where(entry => entry.Decision == FillScheduleDecision.Excluded).ToArray();
}

/// <summary>One ticker the schedule may fill, with what the record already holds.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="State">What the record already holds.</param>
public sealed record FillScheduleCandidate(Guid OpportunityId, string Symbol, FillDataState State);

/// <summary>
/// Allocates the remaining budget across the tracked tickers (<c>WAVE-3.54</c>, <c>WI-0237</c>). The order is by need, not by symbol:
/// a ticker with no bars is filled before one whose record is merely short of history, and a deterministic symbol tie-break keeps the same
/// rows producing the same schedule. Every candidate is planned with the budget **as it stands after the earlier tickers spent theirs**, so a
/// ticker that does not fit is deferred with the reason instead of being attempted and refused.
/// </summary>
public static class FillSchedulePlanner
{
    /// <summary>Builds the schedule.</summary>
    /// <param name="symbols">The tickers to consider, in any order.</param>
    /// <param name="budget">The policy decision in force.</param>
    /// <param name="years">Span of history each fill asks for.</param>
    /// <param name="now">The clock the freshness rules read.</param>
    /// <returns>The schedule, with every ticker in the order it was considered.</returns>
    public static FillSchedule Plan(
        IReadOnlyList<FillScheduleCandidate> symbols,
        RefreshDecision budget,
        int years,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(symbols);
        ArgumentNullException.ThrowIfNull(budget);

        var remaining = Math.Min(budget.Day.Remaining, budget.Month.Remaining);
        var renewsAt = BindingRenewal(budget);
        var entries = new List<FillScheduleEntry>();
        var planned = 0;

        foreach (var candidate in symbols
            .OrderByDescending(candidate => Need(candidate.State, now))
            .ThenBy(candidate => candidate.Symbol, StringComparer.Ordinal))
        {
            // The plan is made against what is left, so the cost is the cost this ticker would actually add.
            if (candidate.State.IneligibleReason is { Length: > 0 } ineligible)
            {
                // No plan is made for a row that cannot be filled: a plan would price calls it must never spend.
                var excludedPlan = new FillPlan(
                    candidate.Symbol,
                    remaining,
                    renewsAt,
                    [new FillStepPlan("this row", 0, FillStepDecision.Defer, ineligible)]);

                entries.Add(new FillScheduleEntry(
                    candidate.OpportunityId,
                    candidate.Symbol,
                    Need(candidate.State, now),
                    excludedPlan,
                    FillScheduleDecision.Excluded,
                    ineligible));

                continue;
            }

            var plan = FillPlanner.Plan(candidate.Symbol, budget, candidate.State, years, now, remaining);
            var cost = plan.PlannedCost;

            if (cost == 0)
            {
                // Nothing to spend can mean two different things: the record is current, or the budget is spent. The plan says which.
                var deferred = plan.Steps.FirstOrDefault(step => step.Decision == FillStepDecision.Defer);

                entries.Add(new FillScheduleEntry(
                    candidate.OpportunityId,
                    candidate.Symbol,
                    Need(candidate.State, now),
                    plan,
                    deferred is null ? FillScheduleDecision.Run : FillScheduleDecision.Defer,
                    deferred is null
                        ? "the record is already current; the ticker costs nothing."
                        : deferred.Reason ?? $"the budget cannot pay; it renews at {renewsAt:u}."));

                continue;
            }

            if (cost > remaining)
            {
                entries.Add(new FillScheduleEntry(
                    candidate.OpportunityId,
                    candidate.Symbol,
                    Need(candidate.State, now),
                    plan,
                    FillScheduleDecision.Defer,
                    $"needs {cost} call(s) and {remaining} remain; the budget renews at {renewsAt:u}."));

                continue;
            }

            remaining -= cost;
            planned += cost;
            entries.Add(new FillScheduleEntry(
                candidate.OpportunityId,
                candidate.Symbol,
                Need(candidate.State, now),
                plan,
                FillScheduleDecision.Run,
                null));
        }

        return new FillSchedule(entries, planned, Math.Min(budget.Day.Remaining, budget.Month.Remaining), renewsAt);
    }

    /// <summary>
    /// How much a ticker needs the calls: no bars is the strongest need, then no filings, then no statements, then a stale series, then a
    /// short history. The rank is deliberately coarse — it orders a queue, it does not score an investment.
    /// </summary>
    private static int Need(FillDataState state, DateTimeOffset now)
    {
        var need = 0;

        if (state.BarCount == 0)
        {
            need += 100;
        }
        else if (state.NewestBarDate is { } newest && now.UtcDateTime.Date - newest.Date > FillPlanner.FreshBars)
        {
            need += 25;
        }

        if (state.FilingCount == 0)
        {
            need += 50;
        }

        if (state.StatementPeriods == 0)
        {
            need += 40;
        }

        if (state.BarCount < state.StatementPeriods * 4)
        {
            need += 10;
        }

        return need;
    }


    private static DateTimeOffset BindingRenewal(RefreshDecision budget)
    {
        var day = budget.Day;
        var month = budget.Month;

        if (day.Remaining <= 0 && month.Remaining <= 0)
        {
            return day.NextWindowStart >= month.NextWindowStart ? day.NextWindowStart : month.NextWindowStart;
        }

        if (month.Remaining <= 0)
        {
            return month.NextWindowStart;
        }

        return day.Remaining <= 0 ? day.NextWindowStart : month.NextWindowStart;
    }
}
