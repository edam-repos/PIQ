using Microsoft.Extensions.Logging;
using PIQ.Application.Scheduling;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;

namespace PIQ.Application.Opportunities;

/// <summary>One ticker the schedule filled (<c>WAVE-3.54</c>, <c>WI-0237</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="Rows">Rows the fill wrote.</param>
/// <param name="Refused">What the sources refused.</param>
public sealed record FillScheduleRun(Guid OpportunityId, string Symbol, int Rows, IReadOnlyList<string> Refused);

/// <summary>What one scheduled fill run did.</summary>
/// <param name="Schedule">The schedule it executed.</param>
/// <param name="Runs">What each filled ticker wrote.</param>
/// <param name="RowsWritten">Rows written across the run.</param>
public sealed record FillScheduleReport(
    FillSchedule Schedule,
    IReadOnlyList<FillScheduleRun> Runs,
    int RowsWritten);

/// <summary>
/// Spends the tier's remaining calls across the tracked tickers (<c>WAVE-3.54</c>, <c>WI-0237</c>): the plan is read first (no call spent),
/// then the tickers the budget reaches are filled in need order. It exists because one fill at a time leaves the day's budget unspent while
/// another ticker stays empty — the budget is a shared, finite resource and the schedule is how it is shared.
/// </summary>
public interface IOpportunityFillScheduleService
{
    /// <summary>Plans the schedule without spending anything.</summary>
    /// <param name="years">Span of history each fill asks for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The schedule.</returns>
    Task<FillSchedule> PlanAsync(int years, CancellationToken cancellationToken = default, Guid? groupId = null);

    /// <summary>Executes the scheduled fills that fit the budget.</summary>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="years">Span of history each fill asks for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run did.</returns>
    Task<FillScheduleReport> RunAsync(
        string actor,
        int years,
        CancellationToken cancellationToken = default, Guid? groupId = null);
}

/// <summary>
/// Default schedule: it reuses the smart fill for every ticker, so a scheduled fill is indistinguishable from one a reader asked for — the
/// same plan, the same freshness rules, the same budget. Allocating before executing is what keeps the budget from being consumed by the first
/// ticker in the list.
/// </summary>
public sealed class OpportunityFillScheduleService(
    ITrackedTickerReader tickers,
    IFillStateReader state,
    IRefreshPolicy policy,
    IOpportunityFillService fill,
    TimeProvider timeProvider,
    ILogger<OpportunityFillScheduleService> logger) : IOpportunityFillScheduleService
{
    /// <inheritdoc />
    public async Task<FillSchedule> PlanAsync(int years, CancellationToken cancellationToken = default, Guid? groupId = null)
    {
        var tracked = await tickers.ReadTickersAsync(cancellationToken, groupId).ConfigureAwait(false);
        var candidates = new List<FillScheduleCandidate>(tracked.Count);

        foreach (var ticker in tracked)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var recorded = await state.ReadAsync(ticker.OpportunityId, cancellationToken).ConfigureAwait(false);
            candidates.Add(new FillScheduleCandidate(ticker.OpportunityId, ticker.Symbol, recorded));
        }

        var budget = await policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);

        return FillSchedulePlanner.Plan(candidates, budget, years, timeProvider.GetUtcNow());
    }

    /// <inheritdoc />
    public async Task<FillScheduleReport> RunAsync(
        string actor,
        int years,
        CancellationToken cancellationToken = default,
        Guid? groupId = null)
    {
        var schedule = await PlanAsync(years, cancellationToken, groupId).ConfigureAwait(false);
        var runs = new List<FillScheduleRun>();
        var written = 0;

        foreach (var entry in schedule.Runs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A ticker whose plan costs nothing is already current; filling it would spend a call to learn that.
            if (entry.Plan.PlannedCost == 0)
            {
                continue;
            }

            var report = await fill.FillAsync(entry.OpportunityId, actor, years, cancellationToken).ConfigureAwait(false);

            if (report is null)
            {
                continue;
            }

            written += report.RowsWritten;
            runs.Add(new FillScheduleRun(
                entry.OpportunityId,
                entry.Symbol,
                report.RowsWritten,
                report.Steps.SelectMany(step => step.Refused).ToArray()));
        }

        logger.LogInformation(
            "Fill schedule: planned {Planned} call(s) across {Tickers} ticker(s), filled {Filled}, wrote {Rows} row(s).",
            schedule.PlannedCost,
            schedule.Entries.Count,
            runs.Count,
            written);

        return new FillScheduleReport(schedule, runs, written);
    }
}
