using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;

namespace PIQ.Application.Opportunities;

/// <summary>One step of a fill (<c>WAVE-3.51</c>, <c>WI-0233</c>; planned under <c>WAVE-3.52</c>, <c>WI-0235</c>).</summary>
/// <param name="Name">What the step fills, in the reader's words.</param>
/// <param name="Ran">Whether the step ran and wrote something.</param>
/// <param name="Rows">Rows the step wrote.</param>
/// <param name="Refused">Why the step or one of its sources could not be served.</param>
/// <param name="Decision">What the plan decided for the step: run, skipped as fresh, or deferred.</param>
/// <param name="Cost">Calls the step cost (zero when it did not run).</param>
/// <param name="Reason">Why the step did not run, or why it ran shorter than asked.</param>
public sealed record FillStep(
    string Name,
    bool Ran,
    int Rows,
    IReadOnlyList<string> Refused,
    FillStepDecision Decision = FillStepDecision.Run,
    int Cost = 0,
    string? Reason = null);

/// <summary>What one fill of a tracked ticker's record did, step by step.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the record belongs to.</param>
/// <param name="Steps">The steps, in the order they ran.</param>
/// <param name="RowsWritten">Rows written across every step.</param>
/// <param name="PlannedCost">Calls the plan intended to spend.</param>
/// <param name="BudgetRemaining">Calls the tier still allowed when the plan was made.</param>
public sealed record OpportunityFillReport(
    Guid OpportunityId,
    string Symbol,
    IReadOnlyList<FillStep> Steps,
    int RowsWritten,
    int PlannedCost = 0,
    long BudgetRemaining = 0);

/// <summary>
/// Fills whatever a tracked ticker's record is missing (<c>WAVE-3.51</c>, <c>WI-0233</c>), and does so inside the subscription's budget
/// (<c>WAVE-3.52</c>, <c>WI-0235</c>): the plan is made first, from the policy in force and what the record already holds, so a call the tier
/// cannot pay for is never attempted and a call for data already captured is never spent.
/// </summary>
public interface IOpportunityFillService
{
    /// <summary>Plans a fill without spending anything.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="years">Span of history requested.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plan, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<FillPlan?> PlanAsync(
        Guid opportunityId,
        int years,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the planned steps that fit the budget.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="years">Span of history to backfill.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The step report, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityFillReport?> FillAsync(
        Guid opportunityId,
        string actor,
        int years,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default fill: it delegates to the refresh, backfill and filing captures that already exist rather than writing anything itself, so the
/// single ingestion hand keeps applying to every call — and it executes only what the plan allowed.
/// </summary>
public sealed class OpportunityFillService(
    IOpportunityRefreshService refresh,
    IBarBackfillService backfill,
    IOpportunityRepository opportunities,
    IFillStateReader state,
    IRefreshPolicy policy,
    TimeProvider timeProvider,
    ILogger<OpportunityFillService> logger) : IOpportunityFillService
{
    /// <inheritdoc />
    public async Task<FillPlan?> PlanAsync(
        Guid opportunityId,
        int years,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        // Reading the budgets costs nothing; it is the decision a fill would take, not the fill.
        var decision = await policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);
        var recorded = await state.ReadAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        return FillPlanner.Plan(
            opportunity.Identity.Symbol,
            decision,
            recorded,
            years,
            timeProvider.GetUtcNow());
    }

    /// <inheritdoc />
    public async Task<OpportunityFillReport?> FillAsync(
        Guid opportunityId,
        string actor,
        int years,
        CancellationToken cancellationToken = default)
    {
        var plan = await PlanAsync(opportunityId, years, cancellationToken).ConfigureAwait(false);

        if (plan is null)
        {
            return null;
        }

        var steps = new List<FillStep>();
        var written = 0;

        foreach (var planned in plan.Steps)
        {
            if (planned.Decision != FillStepDecision.Run)
            {
                steps.Add(new FillStep(
                    planned.Name,
                    Ran: false,
                    Rows: 0,
                    Refused: [],
                    planned.Decision,
                    Cost: 0,
                    planned.Reason));

                continue;
            }

            if (planned.Name.StartsWith("history", StringComparison.Ordinal))
            {
                var bars = await backfill.BackfillAsync(opportunityId, planned.Cost, actor, cancellationToken)
                    .ConfigureAwait(false);

                written += bars?.RowsWritten ?? 0;

                steps.Add(new FillStep(
                    planned.Name,
                    (bars?.RowsWritten ?? 0) > 0,
                    bars?.RowsWritten ?? 0,
                    bars?.Refused ?? [],
                    FillStepDecision.Run,
                    planned.Cost,
                    planned.Reason));

                continue;
            }

            if (planned.Name.StartsWith("the filing index", StringComparison.Ordinal))
            {
                var filings = await refresh.RefreshFilingsAsync(opportunityId, actor, cancellationToken)
                    .ConfigureAwait(false);

                written += filings?.RowsWritten ?? 0;

                steps.Add(new FillStep(
                    planned.Name,
                    (filings?.RowsWritten ?? 0) > 0,
                    filings?.RowsWritten ?? 0,
                    filings?.Refused ?? [],
                    FillStepDecision.Run,
                    planned.Cost,
                    planned.Reason));

                continue;
            }

            var refreshed = await refresh.RefreshAsync(opportunityId, actor, cancellationToken).ConfigureAwait(false);

            if (refreshed is null)
            {
                return null;
            }

            var rows = refreshed.ProfileRows + refreshed.StatisticsRows + refreshed.BarRows
                       + refreshed.StatementRows + refreshed.SegmentRows + refreshed.NewsRows;
            written += rows;

            steps.Add(new FillStep(
                planned.Name,
                rows > 0,
                rows,
                refreshed.Refused,
                FillStepDecision.Run,
                planned.Cost,
                planned.Reason));
        }

        logger.LogInformation(
            "Filled {Symbol}: planned {Planned} call(s), spent {Spent}, wrote {Rows} row(s).",
            plan.Symbol,
            plan.PlannedCost,
            steps.Where(step => step.Ran).Sum(step => step.Cost),
            written);

        return new OpportunityFillReport(
            opportunityId,
            plan.Symbol,
            steps,
            written,
            plan.PlannedCost,
            plan.BudgetRemaining);
    }
}
