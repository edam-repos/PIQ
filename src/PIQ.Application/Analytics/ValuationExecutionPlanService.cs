using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>
/// One recorded staged plan as the API serves it (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>): the shape, the ladder or the
/// instalment terms, the recorded inputs it was built from, and the statement that it is not an order.
/// </summary>
/// <param name="PlanId">The row's identity.</param>
/// <param name="OpportunityId">The opportunity it belongs to.</param>
/// <param name="AssessmentId">The recorded assessment it was built from.</param>
/// <param name="AssumptionSetId">The set that assessment named.</param>
/// <param name="AssumptionSetVersion">That set's version.</param>
/// <param name="WeightedValue">The recorded weighted value the ladder's discounts were taken from, or <c>null</c>.</param>
/// <param name="MarginOfSafety">The margin the assessment's set authored, or <c>null</c>.</param>
/// <param name="LastClose">The last recorded close at the instant the plan was recorded, or <c>null</c>.</param>
/// <param name="LastSession">The session that close belongs to, or <c>null</c>.</param>
/// <param name="Shape"><c>Tranches</c> or <c>Instalments</c>.</param>
/// <param name="Tranches">The ladder, empty for an instalment plan.</param>
/// <param name="InstalmentAmount">The instalment amount, or <c>null</c> for a ladder.</param>
/// <param name="InstalmentCadence">The cadence, or <c>null</c> for a ladder.</param>
/// <param name="InstalmentCount">The instalment count, or <c>null</c> for a ladder.</param>
/// <param name="NotAnOrderStatement">The stored statement that the platform places no order and holds no position.</param>
/// <param name="Rationale">Why the plan exists, in the author's words.</param>
/// <param name="Author">Principal that recorded it.</param>
/// <param name="RecordedAt">Instant it was recorded (UTC).</param>
/// <param name="Note">What a plan is, and what it is not.</param>
public sealed record ValuationExecutionPlanModel(
    Guid PlanId,
    Guid OpportunityId,
    Guid AssessmentId,
    Guid AssumptionSetId,
    int AssumptionSetVersion,
    decimal? WeightedValue,
    decimal? MarginOfSafety,
    decimal? LastClose,
    DateTime? LastSession,
    string Shape,
    IReadOnlyList<ValuationPlanTranche> Tranches,
    decimal? InstalmentAmount,
    string? InstalmentCadence,
    int? InstalmentCount,
    string NotAnOrderStatement,
    string Rationale,
    string Author,
    DateTimeOffset RecordedAt,
    string Note);

/// <summary>
/// The plan read of one opportunity (<c>WAVE-4.6</c>, <c>WI-0251</c>): the latest recorded plan, or the named absence.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Plan">The latest recorded plan, or <c>null</c>.</param>
/// <param name="Absence">Why none is recorded, or <c>null</c> when one is.</param>
/// <param name="Note">What a plan is, and what it is not.</param>
public sealed record ValuationExecutionPlanRead(
    Guid OpportunityId,
    string Symbol,
    ValuationExecutionPlanModel? Plan,
    string? Absence,
    string Note);

/// <summary>The answer to one recording attempt: the row, or the status and the sentence that refused it.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Plan">The recorded plan after a successful write.</param>
/// <param name="Problem">The one sentence naming why nothing was recorded, when nothing was.</param>
/// <param name="Refusals">Every reason the submission cannot be recorded, when it earned any.</param>
public sealed record ValuationExecutionPlanResult(
    int StatusCode,
    ValuationExecutionPlanModel? Plan,
    string? Problem,
    IReadOnlyList<ValuationPlanRefusal> Refusals);

/// <summary>
/// Records a staged plan and serves it back (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>).
/// </summary>
public interface IValuationExecutionPlanService
{
    /// <summary>Reads the latest recorded plan, or the named absence.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationExecutionPlanRead?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Records one immutable plan over the latest recorded assessment.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="draft">The submission.</param>
    /// <param name="author">Principal recording it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded row, or the status and the reasons that refused it.</returns>
    Task<ValuationExecutionPlanResult> RecordAsync(
        Guid opportunityId,
        ValuationExecutionPlanDraft? draft,
        string author,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Records PIQ 09 §5.5's staged plan as a record of intention (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>It names the assessment it was built from, and the assessment must be the latest.</b> The row records the assessment id,
/// the set id and version, the weighted value, the margin and the close it used. A plan naming an assessment that is no longer
/// the latest is a <b>409</b> asking for a fresh read: the weighted value may have moved since the analyst saw it, and a plan
/// that silently re-priced would be the one thing this stage's posture forbids.
/// </para>
/// <para>
/// <b>Nothing executes.</b> The service writes one row and no other table; it holds no broker, no order and no fill, and it
/// writes the not-an-order statement onto the row itself (<c>D9</c>).
/// </para>
/// </remarks>
public sealed class ValuationExecutionPlanService : IValuationExecutionPlanService
{
    /// <summary>What the read says when nothing is recorded.</summary>
    public const string AbsenceNote =
        "No staged plan is recorded for this opportunity. A plan is built from a recorded assessment by an account holding " +
        "Thesis.Modify, and until one is recorded there is no ladder and no schedule to read — and nothing is substituted for it.";

    private readonly SqlServerDbContext _db;
    private readonly IValuationInputService _coverage;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record.</param>
    /// <param name="coverage">The record's last close and the balance-sheet read (<c>WAVE-4.1</c>).</param>
    /// <param name="timeProvider">Clock for the recorded instant.</param>
    public ValuationExecutionPlanService(
        SqlServerDbContext db,
        IValuationInputService coverage,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(coverage);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _coverage = coverage;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ValuationExecutionPlanRead?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var symbol = await SymbolAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (symbol is null)
        {
            return null;
        }

        var latest = await _db.ValuationExecutionPlans
            .AsNoTracking()
            .Where(plan => plan.OpportunityId == opportunityId)
            .OrderByDescending(plan => plan.RecordedAt)
            .ThenByDescending(plan => plan.PlanId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return new(
            opportunityId,
            symbol,
            latest is null ? null : Map(latest),
            latest is null ? AbsenceNote : null,
            ValuationPlanRules.MethodNote);
    }

    /// <inheritdoc />
    public async Task<ValuationExecutionPlanResult> RecordAsync(
        Guid opportunityId,
        ValuationExecutionPlanDraft? draft,
        string author,
        CancellationToken cancellationToken = default)
    {
        var symbol = await SymbolAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (symbol is null)
        {
            return new(404, null, $"No opportunity is recorded with identifier '{opportunityId}'.", []);
        }

        var assessment = await _db.ValuationAssessments
            .AsNoTracking()
            .Where(row => row.OpportunityId == opportunityId)
            .OrderByDescending(row => row.CalculatedAt)
            .ThenByDescending(row => row.AssessmentId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (assessment is null)
        {
            return new(
                409,
                null,
                "No assessment is recorded for this opportunity, so there is no recorded weighted value to plan against. An " +
                "account holding Analytics.Execute records one first (WAVE-4.5), and the plan then names it.",
                []);
        }

        if (draft?.AssessmentId is { } named && named != Guid.Empty && named != assessment.AssessmentId)
        {
            return new(
                409,
                null,
                $"The plan names assessment '{named}', which is not the latest recorded assessment for this opportunity " +
                $"('{assessment.AssessmentId}'). A weighted value may have moved since that assessment was read, so the plan is " +
                "re-recorded against the latest one rather than priced against a superseded value.",
                []);
        }

        if (assessment.IsAssessable is false || assessment.WeightedValue is null)
        {
            return new(
                409,
                null,
                "The latest assessment holds no probability-weighted value — no scenario produced a composite — so there is " +
                "nothing for a ladder's discounts to be taken from and no plan is invented.",
                []);
        }

        var validation = ValuationPlanRules.Validate(draft, assessment.WeightedValue);

        if (!validation.IsAccepted)
        {
            return new(400, null, validation.Problem, validation.Refusals);
        }

        var margin = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.AssumptionSetId == assessment.AssumptionSetId)
            .Select(set => new { set.MarginOfSafety })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var (aggregates, _) = await _coverage
            .ReadAggregatesAsync(opportunityId, symbol, cancellationToken)
            .ConfigureAwait(false);

        var values = validation.Values!;

        var plan = new ValuationExecutionPlan
        {
            PlanId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            AssessmentId = assessment.AssessmentId,
            AssumptionSetId = assessment.AssumptionSetId,
            AssumptionSetVersion = assessment.AssumptionSetVersion,
            WeightedValue = assessment.WeightedValue,
            MarginOfSafety = margin?.MarginOfSafety,
            LastClose = aggregates.LastClose,
            LastSession = aggregates.LastSession,
            Shape = values.Shape,
            TranchesJson = StoredPlanTranches.Serialize(values.Tranches),
            InstalmentAmount = values.InstalmentAmount,
            InstalmentCadence = values.InstalmentCadence,
            InstalmentCount = values.InstalmentCount,
            NotAnOrderStatement = ValuationPlanRules.NotAnOrderStatement,
            Rationale = draft!.Rationale!.Trim(),
            Author = author,
            RecordedAt = _timeProvider.GetUtcNow(),
        };

        _db.ValuationExecutionPlans.Add(plan);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new(201, Map(plan), null, []);
    }

    private async Task<string?> SymbolAsync(Guid opportunityId, CancellationToken cancellationToken) =>
        await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => opportunity.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

    private static ValuationExecutionPlanModel Map(ValuationExecutionPlan plan) =>
        new(
            plan.PlanId,
            plan.OpportunityId,
            plan.AssessmentId,
            plan.AssumptionSetId,
            plan.AssumptionSetVersion,
            plan.WeightedValue,
            plan.MarginOfSafety,
            plan.LastClose,
            plan.LastSession,
            plan.Shape,
            StoredPlanTranches.Deserialize(plan.TranchesJson),
            plan.InstalmentAmount,
            plan.InstalmentCadence,
            plan.InstalmentCount,
            plan.NotAnOrderStatement,
            plan.Rationale,
            plan.Author,
            plan.RecordedAt,
            ValuationPlanRules.MethodNote);
}

/// <summary>
/// The stored shape of a tranche ladder (<c>WAVE-4.6</c>, <c>WI-0251</c>): one owner of the serialization, so the write and the
/// read cannot disagree about what a recorded rung is.
/// </summary>
/// <remarks>
/// A ladder is one row's document because a plan is one immutable row: the rungs are read as they were authored, and a document
/// that cannot be parsed is served as no ladder rather than as a failed read — the row's own shape and inputs remain the record.
/// </remarks>
internal static class StoredPlanTranches
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializes the rungs for the stored column.</summary>
    /// <param name="tranches">The accepted rungs.</param>
    /// <returns>The JSON document.</returns>
    public static string Serialize(IReadOnlyList<ValuationPlanTranche> tranches) =>
        JsonSerializer.Serialize(tranches, Options);

    /// <summary>Reads the stored column back, or an empty ladder when it cannot be read.</summary>
    /// <param name="json">The stored document.</param>
    /// <returns>The recorded rungs.</returns>
    public static IReadOnlyList<ValuationPlanTranche> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<ValuationPlanTranche[]>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
