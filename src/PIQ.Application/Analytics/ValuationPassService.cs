using Microsoft.EntityFrameworkCore;
using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>One ticker a valuation pass would touch (<c>WAVE-6.8</c>, <c>WI-0335</c>): the symbol and what the pass can do with it.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Readiness">
/// <c>ready</c> when a set exists; otherwise <c>platform-default</c>, the marker that the pass records a provisional default from the
/// form's starting values (<c>WAVE-6.14</c>, <c>DEC-198</c>).
/// </param>
public sealed record ValuationPassTarget(Guid OpportunityId, string Symbol, string Readiness)
{
    /// <summary>Whether the pass can assess this ticker as it stands.</summary>
    public bool IsReady => string.Equals(Readiness, "ready", StringComparison.Ordinal);

    /// <summary>Whether the pass records a provisional default for this ticker before assessing it.</summary>
    public bool NeedsDefault => !IsReady;
}

/// <summary>
/// What a valuation pass would do, stated before it does anything (<c>WAVE-6.8</c>): the scope it resolved, every ticker it would touch, and which
/// of them already have a set.
/// </summary>
/// <param name="GroupId">The group the pass is scoped to, or <c>null</c> for every tracked ticker.</param>
/// <param name="Scope">What the scope is, in words.</param>
/// <param name="Targets">One entry per ticker, in symbol order.</param>
/// <param name="WithSet">How many already carry a set and are assessed as they stand.</param>
/// <param name="NeedDefault">How many get a provisional default from the form's starting values before they are assessed.</param>
/// <param name="Note">What the plan is, and what it will not do.</param>
public sealed record ValuationPassPlan(
    Guid? GroupId,
    string Scope,
    IReadOnlyList<ValuationPassTarget> Targets,
    int WithSet,
    int NeedDefault,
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

    /// <summary>
    /// Runs the pass: a marked provisional default for every ticker without a set, then the MOIF assessment and the valuation assessment for
    /// every ticker in the scope, naming what it could not do.
    /// </summary>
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
/// named — and since <c>DEC-198</c> records a **provisional default** from the form's starting values when a ticker has no set.
/// </summary>
/// <remarks>
/// <para>
/// <b>The group is the scope, resolved at run time.</b> A ticker added to the group is included next run; nothing is frozen into a list. With no
/// group, the scope is every tracked ticker, archived ones excluded unless asked for.
/// </para>
/// <para>
/// <b>A ticker with a set is assessed as it stands; one without gets a marked provisional default first.</b> <c>WAVE-6.10</c> refused to author
/// assumptions for the analyst. <c>DEC-198</c> reverses that for the starting position only: the pass may record the form's starting values
/// (<c>PlatformDefaults</c>) as a provisional default, marked <c>IsPlatformDefault</c>, with a reason that says so. The analyst's own set
/// supersedes it like any other version; the default is never mistaken for an analyst's judgement, and the board marks the row.
/// </para>
/// </remarks>
public sealed class ValuationPassService : IValuationPassService
{
    /// <summary>The readiness a target carries when the pass can assess it as it stands.</summary>
    public const string Ready = "ready";

    /// <summary>The readiness a target carries when the pass will first record a provisional default (DEC-198).</summary>
    public const string NeedsDefaultReadiness = "platform-default — the run records the form's starting values for review";

    /// <summary>The reason the pass records on every assessment it writes, so the row says why it exists.</summary>
    public const string PassRationale = "Group-scoped valuation pass: assessed from the recorded assumptions.";

    /// <summary>
    /// What the plan and the report say about rows the platform does not show (<c>WAVE-6.15</c>, <c>WI-0342</c>): they are outside the scope and
    /// are not work.
    /// </summary>
    public const string ExcludedNote =
        "Rows the platform does not show — the fixture prefix SMOKE-*, a symbol that never resolved to an exchange such as UNKNOWN, or a symbol " +
        "that is not a ticker — are outside the valuation scope: they are not work, and they get no default and no assessment.";

    /// <summary>The reason recorded on a provisional default set, so no reader mistakes it for an analyst's judgement.</summary>
    public const string DefaultReason =
        "Platform provisional default — no analyst set was recorded; these are the form's starting values, not a recommendation. Review and supersede.";

    private readonly SqlServerDbContext _db;
    private readonly ITickerGroupService _groups;
    private readonly IValuationMethodInputService _inputs;
    private readonly IOpportunityMetricsService _metrics;
    private readonly IValuationAssessmentService _assessments;
    private readonly IValuationAssumptionService _assumptions;

    /// <summary>Creates the pass.</summary>
    /// <param name="db">System of record, for the tracked tickers.</param>
    /// <param name="groups">The group read the scope comes from.</param>
    /// <param name="inputs">The authored assumptions read that decides readiness.</param>
    /// <param name="metrics">The MOIF assessment the pass writes.</param>
    /// <param name="assessments">The valuation assessment the pass writes.</param>
    /// <param name="assumptions">The assumption writer the provisional default goes through (<c>DEC-198</c>).</param>
    public ValuationPassService(
        SqlServerDbContext db,
        ITickerGroupService groups,
        IValuationMethodInputService inputs,
        IOpportunityMetricsService metrics,
        IValuationAssessmentService assessments,
        IValuationAssumptionService assumptions)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(assumptions);

        _db = db;
        _groups = groups;
        _inputs = inputs;
        _metrics = metrics;
        _assessments = assessments;
        _assumptions = assumptions;
    }

    /// <summary>
    /// The provisional default the pass records for a ticker with no set (<c>WAVE-6.14</c>, <c>DEC-198</c>): exactly the form's seeded starting
    /// values, so the default is the documented starting point rather than a number invented in the pass.
    /// </summary>
    /// <returns>The draft, with <see cref="DefaultReason"/> as its reason.</returns>
    public static ValuationAssumptionDraft PlatformDefaults() =>
        new(
            HorizonYears: 5,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.2m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                new("Bear", 0.25m, 0.02m, 0.09m, 18m, 0.01m),
                new("Base", 0.50m, 0.08m, 0.10m, 22.5m, 0.02m),
                new("Bull", 0.25m, 0.15m, 0.11m, 27m, 0.03m),
            ],
            Peers: [],
            Reason: DefaultReason);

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
            // WAVE-6.14 (DEC-198): a ticker without a set is not skipped; the run records a marked provisional default before assessing it.
            targets.Add(new(
                ticker.OpportunityId,
                ticker.Symbol,
                inputs?.Inputs is null ? NeedsDefaultReadiness : Ready));
        }

        var withSet = targets.Count(target => target.IsReady);
        var needDefault = targets.Count(target => target.NeedsDefault);

        return new(
            groupId,
            resolved.Scope,
            targets,
            withSet,
            needDefault,
            $"The pass would assess {targets.Count} ticker(s) in {resolved.Scope}: {withSet} already carry a set and {needDefault} would get a provisional default first — the form's starting values, marked as a default and meant to be reviewed and superseded. The default is never mistaken for an analyst's judgement. {ExcludedNote}");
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
        var defaulted = 0;

        foreach (var target in plan.Targets)
        {
            try
            {
                string? defaultNote = null;

                // WAVE-6.14 (DEC-198): a ticker with no set gets a marked provisional default from the form's starting values first.
                // The set goes through the same validated writer and its own version history; an analyst's set supersedes it.
                if (target.NeedsDefault)
                {
                    var authored = await _assumptions
                        .AuthorAsync(
                            target.OpportunityId,
                            PlatformDefaults(),
                            actor,
                            cancellationToken,
                            isPlatformDefault: true)
                        .ConfigureAwait(false);

                    if (authored.Set is null)
                    {
                        items.Add(new(
                            target.Symbol,
                            "skipped",
                            $"the provisional default was not recorded: {authored.Problem ?? "the read named no reason"}"));
                        continue;
                    }

                    defaulted++;
                    defaultNote = $"provisional default recorded (version {authored.Set.Version}); ";
                }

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
                        $"{defaultNote}the valuation assessment was not recorded: {valuation.Problem ?? "the read named no reason"}"));
                    continue;
                }

                assessed++;
                items.Add(new(
                    target.Symbol,
                    "assessed",
                    metrics.Assessment is { } composite
                        ? $"{defaultNote}valuation {valuation.StatusCode}; composite {composite.OpportunityScore.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}"
                        : $"{defaultNote}valuation {valuation.StatusCode} (the composite was not recorded)"));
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
                $"{plan.Scope}: {assessed} assessed, {skipped} skipped and {failed} failed of {plan.Targets.Count} ticker(s); {defaulted} provisional default(s) recorded for tickers that had no set. A provisional default is marked in the row and the reader is meant to review and supersede it; a skipped ticker names what it lacks. {ExcludedNote}"),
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

        // WAVE-6.15 (WI-0342): hidden fixture rows (SMOKE-*), unresolved symbols (UNKNOWN) and malformed symbols are not securities a
        // reader may be shown, so they are not work for the pass either: no default, no assessment, no report line.
        var query = _db.Opportunities.AsNoTracking().Where(OpportunityVisibility.Visible).AsQueryable();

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
