using System.Globalization;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;

namespace PIQ.Application.Opportunities;

/// <summary>What the fill decided to do with one step (<c>WAVE-3.52</c>, <c>WI-0235</c>).</summary>
public enum FillStepDecision
{
    /// <summary>The step will run, within the budget.</summary>
    Run,

    /// <summary>The record already holds this data, so the call would be wasted.</summary>
    SkipFresh,

    /// <summary>The budget cannot pay for the step now; it is named, not attempted.</summary>
    Defer,
}

/// <summary>One planned step of a fill.</summary>
/// <param name="Name">What the step fills, in the reader's words.</param>
/// <param name="Cost">Calls the step would spend.</param>
/// <param name="Decision">Whether it runs, is skipped as fresh, or is deferred.</param>
/// <param name="Reason">Why, when the decision is not <see cref="FillStepDecision.Run"/>.</param>
public sealed record FillStepPlan(string Name, int Cost, FillStepDecision Decision, string? Reason);

/// <summary>
/// The plan a fill would follow (<c>WAVE-3.52</c>, <c>WI-0235</c>): the steps it will run, the calls they cost, and the steps it will not
/// run because the record is fresh or the tier's budget cannot pay — so a reader learns the reason before anything is attempted.
/// </summary>
/// <param name="Symbol">Ticker the plan belongs to.</param>
/// <param name="BudgetRemaining">Calls the tier still allows, or <see cref="long.MaxValue"/> when unlimited.</param>
/// <param name="RenewsAt">When the budget window next opens.</param>
/// <param name="Steps">The steps, in execution order.</param>
public sealed record FillPlan(
    string Symbol,
    long BudgetRemaining,
    DateTimeOffset RenewsAt,
    IReadOnlyList<FillStepPlan> Steps)
{
    /// <summary>Calls the plan will spend when executed.</summary>
    public int PlannedCost => Steps.Where(step => step.Decision == FillStepDecision.Run).Sum(step => step.Cost);

    /// <summary>The steps that will run.</summary>
    public IReadOnlyList<FillStepPlan> Runs =>
        Steps.Where(step => step.Decision == FillStepDecision.Run).ToArray();
}

/// <summary>
/// Plans a fill within the subscription's budget (<c>WAVE-3.52</c>, <c>WI-0235</c>): the platform must not spend a call the tier cannot pay
/// for, and must not spend one on data the record already holds. The order is by what a reader needs first — the current record, then its
/// filings, then history — and the history step shrinks to whatever the budget can still pay for.
/// </summary>
/// <remarks>
/// A budget of zero is not a refusal in disguise: the plan names the renewal and attempts nothing, so the reader sees why before an act
/// fails. The planner is deliberately pure: its inputs are the policy decision, the record's state and the clock.
/// </remarks>
public static class FillPlanner
{
    /// <summary>Call cost of the refresh step (profile, snapshot, bars, statements, segments and news).</summary>
    public const int RefreshCost = 1;

    /// <summary>Call cost of the filing capture.</summary>
    public const int FilingsCost = 1;

    /// <summary>
    /// Sessions a year of history is assumed to hold, so depth can be judged without a provider. It is deliberately below the ~252 trading
    /// sessions a year: the planner must not spend calls re-reading a window the record already covers, and a short history is the cheaper
    /// error than a wasted one (<c>WI-0235</c>).
    /// </summary>
    public const int SessionsPerYear = 200;

    /// <summary>How recent a capture must be to count as fresh.</summary>
    public static readonly TimeSpan FreshCapture = TimeSpan.FromDays(7);

    /// <summary>How recent a recorded session must be for the series to count as current.</summary>
    public static readonly TimeSpan FreshBars = TimeSpan.FromDays(3);

    /// <summary>Builds the plan.</summary>
    /// <param name="symbol">Ticker the plan belongs to.</param>
    /// <param name="budget">The policy decision in force, with both windows.</param>
    /// <param name="state">What the record already holds.</param>
    /// <param name="years">Span of history the caller asked for.</param>
    /// <param name="now">The clock the freshness rules read.</param>
    /// <param name="budgetRemaining">
    /// Calls still available when the caller is planning several fills against one budget (<c>WI-0237</c>); <c>null</c> reads the budget.
    /// </param>
    /// <returns>The plan to execute, or a plan that runs nothing with the renewal named.</returns>
    public static FillPlan Plan(
        string symbol,
        RefreshDecision budget,
        FillDataState state,
        int years,
        DateTimeOffset now,
        long? budgetRemaining = null)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(state);

        var available = budgetRemaining ?? RemainingOf(budget);
        var remaining = available;
        var renewsAt = BindingRenewal(budget);
        var steps = new List<FillStepPlan>();

        Add(
            steps,
            "profile, snapshot, recent bars, statements, segments and news",
            RefreshCost,
            IsRefreshFresh(state, now) ? "the record already holds recent bars, statements, segments and news." : null,
            renewsAt,
            ref remaining);

        Add(
            steps,
            "the filing index",
            FilingsCost,
            IsFilingsFresh(state, now) ? "the filing index was captured within the last week." : null,
            renewsAt,
            ref remaining);

        var wantedYears = Math.Clamp(years, 1, 10);
        var heldYears = state.BarCount / SessionsPerYear;

        if (heldYears >= wantedYears)
        {
            steps.Add(new FillStepPlan(
                $"history to {wantedYears} year(s)",
                wantedYears,
                FillStepDecision.SkipFresh,
                $"the record already holds {state.BarCount} session(s), at least {wantedYears} year(s) of history."));
        }
        else if (remaining <= 0)
        {
            steps.Add(new FillStepPlan(
                $"history to {wantedYears} year(s)",
                wantedYears,
                FillStepDecision.Defer,
                $"the budget cannot pay for {wantedYears} more call(s); it renews at {renewsAt:u}."));
        }
        else
        {
            var affordable = (int)Math.Min(wantedYears, remaining);
            remaining -= affordable;
            steps.Add(new FillStepPlan(
                $"history to {wantedYears} year(s)",
                affordable,
                FillStepDecision.Run,
                affordable < wantedYears
                    ? $"reduced to {affordable} year(s): the budget has {affordable + RemainingOf(budget) - RemainingOf(budget)} call(s) left in this window."
                    : null));
        }

        return new FillPlan(symbol, available, renewsAt, steps);
    }

    private static void Add(
        List<FillStepPlan> steps,
        string name,
        int cost,
        string? freshReason,
        DateTimeOffset renewsAt,
        ref long remaining)
    {
        if (freshReason is not null)
        {
            steps.Add(new FillStepPlan(name, 0, FillStepDecision.SkipFresh, freshReason));
            return;
        }

        if (remaining < cost)
        {
            steps.Add(new FillStepPlan(
                name,
                cost,
                FillStepDecision.Defer,
                $"the budget cannot pay for {cost} call(s); it renews at {renewsAt:u}."));
            return;
        }

        remaining -= cost;
        steps.Add(new FillStepPlan(name, cost, FillStepDecision.Run, null));
    }

    private static bool IsRefreshFresh(FillDataState state, DateTimeOffset now) =>
        state.NewestBarDate is { } newestBar
        && now.UtcDateTime.Date - newestBar.Date <= FreshBars
        && state.StatementPeriods >= 4
        && state.SegmentRows >= 1
        && state.NewsRows >= 1;

    private static bool IsFilingsFresh(FillDataState state, DateTimeOffset now) =>
        state.FilingCount > 0
        && state.NewestFilingRecordedAt is { } recordedAt
        && now - recordedAt <= FreshCapture;

    private static long RemainingOf(RefreshDecision budget)
    {
        var day = budget.Day.Remaining;
        var month = budget.Month.Remaining;

        return Math.Min(day, month);
    }

    /// <summary>
    /// The window that is actually binding. When the month is spent the day cannot help, so naming the day''s renewal would promise a budget
    /// that does not exist; when both are spent the later renewal is the one that frees the act.
    /// </summary>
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
