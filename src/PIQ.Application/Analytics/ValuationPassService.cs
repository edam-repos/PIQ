using Microsoft.EntityFrameworkCore;
using PIQ.Application.Opportunities;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>One ticker a valuation pass would touch (<c>WAVE-6.8</c>, <c>WI-0335</c>): the symbol and what the pass can do with it.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Readiness"><c>ready</c> when the analyst's assumptions are recorded; otherwise the named reason the pass would skip it.</param>
public sealed record ValuationPassTarget(Guid OpportunityId, string Symbol, string Readiness)
{
    /// <summary>Whether the pass can assess this ticker.</summary>
    public bool IsReady => string.Equals(Readiness, "ready", StringComparison.Ordinal);
}

/// <summary>
/// What a valuation pass would do, stated before it does anything (<c>WAVE-6.8</c>): the scope it resolved, every ticker it would touch, and which
/// of them it can actually assess.
/// </summary>
/// <param name="GroupId">The group the pass is scoped to, or <c>null</c> for every tracked ticker.</param>
/// <param name="Scope">What the scope is, in words.</param>
/// <param name="Targets">One entry per ticker, in symbol order.</param>
/// <param name="Ready">How many the pass can assess.</param>
/// <param name="Skipped">How many it would skip, with the reason on each.</param>
/// <param name="Note">What the plan is, and what it will not do.</param>
public sealed record ValuationPassPlan(
    Guid? GroupId,
    string Scope,
    IReadOnlyList<ValuationPassTarget> Targets,
    int Ready,
    int Skipped,
    string Note);

/// <summary>One ticker as a completed pass reports it (<c>WAVE-6.8</c>).</summary>
/// <param name="Symbol">Ticker.</param>
/// <param name="Outcome"><c>assessed</c>, <c>skipped</c> or <c>failed</c>.</param>
/// <param name="Detail">What happened, or why nothing did.</param>
public sealed record ValuationPassItem(string Symbol, string Outcome, string Detail);

/// <summary>What a completed valuation pass did (<c>WAVE-6.8</c>): every ticker it touched, and the totals.</summary>
/// <param name="GroupId">The group the pass was scoped to, or <c>null</c>.</param>
/// <param name="Scope">What the scope was.</param>
/// <param name="Assessed">Tickers whose assessment was recorded.</param>
/// <param name="Skipped">Tickers the pass could not assess, each with its reason.</param>
/// <param name="Failed">Tickers whose assessment threw.</param>
/// <param name="Items">One entry per ticker, in the plan's order.</param>
/// <param name="Note">What the run did, in one sentence.</param>
public sealed record ValuationPassReport(
    Guid? GroupId,
    string Scope,
    int Assessed,
    int Skipped,
    int Failed,
    IReadOnlyList<ValuationPassItem> Items,
    string Note);

/// <summary>The answer to a pass (<c>WAVE-6.8</c>): the report, or the status and sentence that refused it.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Report">The report after a run.</param>
/// <param name="Problem">Why nothing ran, when nothing did.</param>
public sealed record ValuationPassResult(int StatusCode, ValuationPassReport? Report, string? Problem);

/// <summary>Plans and runs the group-scoped valuation pass (<c>WAVE-6.8</c>, <c>WI-0335</c>).</summary>
public interface IValuationPassService
{
    /// <summary>
    /// Plans the pass without writing anything: the group's members (or every tracked ticker when no group is named), what each one is ready for, and
    /// the counts.
    /// </summary>
    /// <param name="groupId">Group to scope to, or <c>null</c> for every tracked ticker.</param>
    /// <param name="includeArchived">Whether archived tickers are included; they are not, by default.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plan, or <c>null</c> when the group is not found.</returns>
    Task<ValuationPassPlan?> PlanAsync(
        Guid? groupId,
        bool includeArchived,
        CancellationToken cancellationToken = default);

    /// <summary>Runs the pass: the MOIF assessment and the valuation assessment for every ready ticker, naming what it skipped.</summary>
    /// <param name="groupId">Group to scope to, or <c>null</c> for every tracked ticker.</param>
    /// <param name="includeArchived">Whether archived tickers are included.</param>
    /// <param name="actor">Principal running it, recorded by the assessments.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The report, or the status and sentence that refused the run.</returns>
    Task<ValuationPassResult> RunAsync(
        Guid? groupId,
        bool includeArchived,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The group-scoped valuation pass (<c>WAVE-6.8</c>, <c>WI-0335</c>): it assesses the tickers a group holds — or every tracked ticker when no group is
/// named — and refuses to invent the inputs a ticker lacks.
/// </summary>
/// <remarks>
/// <para>
/// <b>The group is the scope, resolved at run time.</b> A ticker added to the group is included next run; nothing is frozen into a list. With no
/// group, the scope is every tracked ticker, archived ones excluded unless asked for.
/// </para>
/// <para>
/// <b>It assesses what has inputs.</b> The pass records the MOIF assessment and the valuation assessment for a ticker whose analyst-authored
/// assumptions exist; a ticker without them is skipped with the reason, because the platform does not author assumptions for the analyst. That is the
/// honest outcome and the report says which tickers need inputs.
/// </para>
/// </remarks>
public sealed class ValuationPassService : IValuationPassService
{
    /// <summary>The readiness a target carries when the pass can assess it.</summary>
    public const string Ready = "ready";

    /// <summary>The readiness a target carries when no assumptions are recorded.</summary>
    public const string NoAssumptions = "no-assumptions — the valuation needs the analyst's assumptions";

    /// <summary>The reason the pass records on every assessment it writes, so the row says why it exists.</summary>
    public const string PassRationale = "Group-scoped valuation pass: assessed from the recorded assumptions.";

    private readonly SqlServerDbContext _db;
    private readonly ITickerGroupService _groups;
    private readonly IValuationMethodInputService _inputs;
    private readonly IOpportunityMetricsService _metrics;
    private readonly IValuationAssessmentService _assessments;

    /// <summary>Creates the pass.</summary>
    /// <param name="db">System of record, for the tracked tickers.</param>
    /// <param name="groups">The group read the scope comes from.</param>
    /// <param name="inputs">The authored assumptions read that decides readiness.</param>
    /// <param name="metrics">The MOIF assessment the pass writes.</param>
    /// <param name="assessments">The valuation assessment the pass writes.</param>
    public ValuationPassService(
        SqlServerDbContext db,
        ITickerGroupService groups,
        IValuationMethodInputService inputs,
        IOpportunityMetricsService metrics,
        IValuationAssessmentService assessments)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(assessments);

        _db = db;
        _groups = groups;
        _inputs = inputs;
        _metrics = metrics;
        _assessments = assessments;
    }

    /// <inheritdoc />
    public async Task<ValuationPassPlan?> PlanAsync(
        Guid? groupId,
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveAsync(groupId, includeArchived, cancellationToken).ConfigureAwait(false);

        if (resolved is null)
        {
            return null;
        }

        var targets = new List<ValuationPassTarget>(resolved.Tickers.Count);

        foreach (var ticker in resolved.Tickers)
        {
            var inputs = await _inputs.GetAsync(ticker.OpportunityId, cancellationToken).ConfigureAwait(false);

            // WAVE-6.10 (WI-0337): the read returns a projection even when nothing is authored — readiness is the authored set, not the read.
            targets.Add(new(
                ticker.OpportunityId,
                ticker.Symbol,
                inputs?.Inputs is null ? NoAssumptions : Ready));
        }

        var ready = targets.Count(target => target.IsReady);

        return new(
            groupId,
            resolved.Scope,
            targets,
            ready,
            targets.Count - ready,
            $"The pass would assess {ready} of {targets.Count} ticker(s) in {resolved.Scope}. A ticker without the analyst's assumptions is skipped and named rather than assessed from a default: the platform does not author assumptions for the analyst.");
    }

    /// <inheritdoc />
    public async Task<ValuationPassResult> RunAsync(
        Guid? groupId,
        bool includeArchived,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var plan = await PlanAsync(groupId, includeArchived, cancellationToken).ConfigureAwait(false);

        if (plan is null)
        {
            return new(404, null, $"No ticker group is recorded with identifier '{groupId}'.");
        }

        if (plan.Targets.Count == 0)
        {
            return new(409, null, $"The scope ({plan.Scope}) holds no tracked ticker, so there is nothing to assess.");
        }

        var items = new List<ValuationPassItem>(plan.Targets.Count);
        var assessed = 0;
        var failed = 0;

        foreach (var target in plan.Targets)
        {
            if (!target.IsReady)
            {
                items.Add(new(target.Symbol, "skipped", target.Readiness));
                continue;
            }

            try
            {
                var metrics = await _metrics
                    .AssessAsync(target.OpportunityId, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                var valuation = await _assessments
                    .RecordAsync(
                        target.OpportunityId,
                        new ValuationAssessmentDraft(PassRationale),
                        actor,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (valuation.Assessment is null)
                {
                    items.Add(new(
                        target.Symbol,
                        "skipped",
                        $"the valuation assessment was not recorded: {valuation.Problem ?? "the read named no reason"}"));
                    continue;
                }

                assessed++;
                items.Add(new(
                    target.Symbol,
                    "assessed",
                    metrics.Assessment is { } composite
                        ? $"valuation {valuation.StatusCode}; composite {composite.OpportunityScore.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}"
                        : $"valuation {valuation.StatusCode} (the composite was not recorded)"));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                items.Add(new(target.Symbol, "failed", exception.Message));
            }
        }

        var skipped = items.Count(item => item.Outcome == "skipped");

        return new(
            200,
            new(
                groupId,
                plan.Scope,
                assessed,
                skipped,
                failed,
                items,
                $"{plan.Scope}: {assessed} assessed, {skipped} skipped and {failed} failed of {plan.Targets.Count} ticker(s). A skipped ticker names what it lacks; nothing was assessed from a default."),
            null);
    }

    /// <summary>Resolves the scope: the group's members, or every tracked ticker, in symbol order.</summary>
    private async Task<Resolved?> ResolveAsync(
        Guid? groupId,
        bool includeArchived,
        CancellationToken cancellationToken)
    {
        string scope;

        if (groupId is { } id)
        {
            var group = await _groups.GetAsync(id, cancellationToken).ConfigureAwait(false);

            if (group.Group is null)
            {
                return null;
            }

            scope = $"group '{group.Group.Name}'";
        }
        else
        {
            scope = includeArchived ? "every tracked ticker, archived included" : "every tracked ticker";
        }

        var query = _db.Opportunities.AsNoTracking().AsQueryable();

        if (groupId is { } scoped)
        {
            var ids = (await _groups.GetAsync(scoped, cancellationToken).ConfigureAwait(false))
                .Group!.MemberOpportunityIds
                .ToArray();

            query = query.Where(opportunity => ids.Contains(opportunity.OpportunityId));
        }

        if (!includeArchived)
        {
            query = query.Where(opportunity => opportunity.ArchivedAt == null);
        }

        var rows = await query
            .Select(opportunity => new { opportunity.OpportunityId, Symbol = opportunity.Identity.Symbol })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var tickers = rows
            .OrderBy(row => row.Symbol, StringComparer.Ordinal)
            .Select(row => new Ticker(row.OpportunityId, row.Symbol))
            .ToArray();

        return new(scope, tickers);
    }

    private sealed record Ticker(Guid OpportunityId, string Symbol);

    private sealed record Resolved(string Scope, IReadOnlyList<Ticker> Tickers);
}
