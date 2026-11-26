using PIQ.Application.Memory;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>One dimension's diagnostic as the API serves it (<c>WI-0146</c>).</summary>
/// <param name="Dimension">Which of the seven dimensions this is.</param>
/// <param name="Pairs">Pairs it could be measured on.</param>
/// <param name="Correlation">Coefficient against realised accuracy, or <c>null</c> when not measurable.</param>
/// <param name="Note">Why the coefficient is absent, or how to read it.</param>
public sealed record DimensionDiagnosticModel(
    MoifDimension Dimension,
    int Pairs,
    decimal? Correlation,
    string Note);

/// <summary>One weight a proposal would move, as the API serves it (<c>WI-0146</c>).</summary>
/// <param name="Dimension">Dimension whose weight moves.</param>
/// <param name="FromWeight">Weight in force.</param>
/// <param name="ToWeight">Weight the proposal would put in force.</param>
/// <param name="DeltaPoints">The move in points of the 0–100 score.</param>
public sealed record MoifWeightChangeModel(
    MoifDimension Dimension,
    decimal FromWeight,
    decimal ToWeight,
    decimal DeltaPoints);

/// <summary>
/// The calibration loop's output (<c>WI-0146</c>, <c>WI-0147</c>): a proposal with its evidence, whether it was recorded
/// in the Digital Investment Memory, and the weight version it would create — never the weights in force.
/// </summary>
/// <param name="IsProposed">Whether the record supported a proposal.</param>
/// <param name="Reason">Why no proposal was made, or <c>null</c>.</param>
/// <param name="FromVersion">Version the diagnostics were read against.</param>
/// <param name="ProposedVersion">Version the proposal would create when applied.</param>
/// <param name="Changes">The weights the proposal moves.</param>
/// <param name="Diagnostics">Every dimension's diagnostic.</param>
/// <param name="PairCount">Recorded outcome pairs read.</param>
/// <param name="MinimumPairs">Pairs the loop needs before proposing.</param>
/// <param name="Rationale">The sentence a person reads.</param>
/// <param name="EvidenceFingerprint">Digest of the pairs, the diagnostics and the proposed weights.</param>
/// <param name="IsRecorded">Whether a learning log was written.</param>
/// <param name="MemoryRecordId">Identity of the learning log, when one was written.</param>
/// <param name="RecordReason">Why nothing was recorded, when nothing was.</param>
/// <param name="Members">Members the cohort resolved to.</param>
/// <param name="MissingOpportunityIds">Requested identifiers with no recorded opportunity.</param>
public sealed record MoifCalibrationModel(
    bool IsProposed,
    string? Reason,
    string FromVersion,
    string ProposedVersion,
    IReadOnlyList<MoifWeightChangeModel> Changes,
    IReadOnlyList<DimensionDiagnosticModel> Diagnostics,
    int PairCount,
    int MinimumPairs,
    string Rationale,
    string EvidenceFingerprint,
    bool IsRecorded,
    Guid? MemoryRecordId,
    string? RecordReason,
    IReadOnlyList<string> Members,
    IReadOnlyList<Guid> MissingOpportunityIds);

/// <summary>
/// The automated-strategy-calibration read (<c>WI-0145</c> … <c>WI-0147</c>): what the recorded outcomes say about the
/// weights in force, and a proposal that a person applies or declines.
/// </summary>
public interface IMoifCalibrationService
{
    /// <summary>Proposes a weight move over a cohort, or states why the record cannot support one.</summary>
    /// <param name="opportunityIds">Canonical opportunity identifiers the cohort names; already validated.</param>
    /// <param name="author">Principal the learning log is attributed to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The proposal and whether it was recorded.</returns>
    Task<MoifCalibrationModel> ProposeAsync(
        IReadOnlyList<Guid> opportunityIds,
        string author,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default <see cref="IMoifCalibrationService"/>: the calculator proposes, the memory stores the proposal, and nothing
/// writes a weight.
/// </summary>
/// <remarks>
/// <para>
/// <b>The evidence is recorded, the authority is not.</b> Each pair is a stored assessment's seven sub-scores beside the
/// accuracy the record now shows for that opportunity; the calculator moves at most two points of weight from the
/// dimension the outcomes separate least to the one they separate most. There is no route that applies a proposal,
/// because applying one changes what every stored opportunity score means — a reviewed contract version, not a request
/// (<c>DEC-115</c>).
/// </para>
/// <para>
/// A refusal is a result: it carries the counts and the coefficient spread it was based on, so "not yet" is readable
/// rather than silent.
/// </para>
/// </remarks>
public sealed class MoifCalibrationService : IMoifCalibrationService
{
    private readonly IPortfolioRiskRepository _cohort;
    private readonly IOpportunityMetricsService _metrics;
    private readonly IForecastVarianceService _variance;
    private readonly IMemoryService _memory;

    /// <summary>Creates the service.</summary>
    /// <param name="cohort">Recorded cohort identity reader.</param>
    /// <param name="metrics">Recorded assessments, including their stored sub-scores.</param>
    /// <param name="variance">Recorded forecast accuracy of each opportunity.</param>
    /// <param name="memory">Digital Investment Memory that receives the proposal.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MoifCalibrationService(
        IPortfolioRiskRepository cohort,
        IOpportunityMetricsService metrics,
        IForecastVarianceService variance,
        IMemoryService memory)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(variance);
        ArgumentNullException.ThrowIfNull(memory);

        _cohort = cohort;
        _metrics = metrics;
        _variance = variance;
        _memory = memory;
    }

    /// <inheritdoc />
    public async Task<MoifCalibrationModel> ProposeAsync(
        IReadOnlyList<Guid> opportunityIds,
        string author,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var members = await _cohort
            .ReadCohortAsync(opportunityIds, cancellationToken)
            .ConfigureAwait(false);

        var resolved = members.Select(member => member.OpportunityId).ToHashSet();
        var missing = opportunityIds.Where(id => !resolved.Contains(id)).ToArray();

        var pairs = new List<MoifOutcomePair>(members.Count);

        foreach (var member in members)
        {
            var history = await _metrics
                .GetHistoryAsync(member.OpportunityId, 1, cancellationToken)
                .ConfigureAwait(false);

            var assessment = history.FirstOrDefault();
            if (assessment is null)
            {
                // An opportunity the platform never assessed has no recorded sub-scores to calibrate against, and
                // recomputing them here would judge the weights with numbers the stored score never used.
                continue;
            }

            var forecast = await _variance
                .AnalyseAsync(member.OpportunityId, cancellationToken)
                .ConfigureAwait(false);

            if (forecast is null || !forecast.Analysis.IsAssessable || forecast.Analysis.RealisedAccuracyPercent is not { } accuracy)
            {
                continue;
            }

            pairs.Add(new MoifOutcomePair(
                member.Symbol,
                assessment.CalculatedAt,
                assessment.Dimensions
                    .Select(dimension => new MoifSubScore(
                        dimension.Dimension,
                        dimension.IsAvailable,
                        dimension.Score,
                        dimension.Rationale,
                        dimension.Evidence))
                    .ToArray(),
                accuracy));
        }

        var proposal = MoifCalibrationCalculator.Propose(pairs);

        var recorded = false;
        Guid? memoryRecordId = null;
        string? recordReason = null;

        if (!proposal.IsProposed)
        {
            // Recording "the record cannot support a proposal yet" as a lesson would fill the memory with non-lessons,
            // exactly as the forecast-variance calibration refuses to (DEC-060).
            recordReason = "Nothing was recorded: a proposal the record cannot support is not a lesson.";
        }
        else
        {
            var validation = await _memory
                .RecordAsync(
                    new MemoryRecordDraft(
                        MemoryRecordKind.Lesson,
                        null,
                        CalibrationSymbol,
                        Title(proposal),
                        Narrative(proposal, members.Count, missing.Length),
                        [proposal.EvidenceFingerprint]),
                    author,
                    cancellationToken)
                .ConfigureAwait(false);

            recorded = validation.IsValid;
            memoryRecordId = validation.Record?.MemoryRecordId;
            recordReason = validation.IsValid ? null : validation.Reason;
        }

        return new MoifCalibrationModel(
            proposal.IsProposed,
            proposal.Reason,
            proposal.FromVersion,
            proposal.ProposedVersion,
            proposal.Changes
                .Select(change => new MoifWeightChangeModel(
                    change.Dimension,
                    change.FromWeight,
                    change.ToWeight,
                    change.DeltaPoints))
                .ToArray(),
            proposal.Diagnostics
                .Select(diagnostic => new DimensionDiagnosticModel(
                    diagnostic.Dimension,
                    diagnostic.Pairs,
                    diagnostic.Correlation,
                    diagnostic.Note))
                .ToArray(),
            proposal.PairCount,
            proposal.MinimumPairs,
            proposal.Rationale,
            proposal.EvidenceFingerprint,
            recorded,
            memoryRecordId,
            recordReason,
            members.Select(member => member.Symbol).ToArray(),
            missing);
    }

    /// <summary>
    /// The symbol a calibration lesson is filed under. A proposal is about the scoring contract rather than one
    /// opportunity, and the memory record has to be findable without naming an opportunity it is not about.
    /// </summary>
    public const string CalibrationSymbol = "MOIF-WEIGHTS";

    private static string Title(MoifWeightProposal proposal) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"MOIF calibration over {proposal.PairCount} recorded outcome pair(s): {proposal.FromVersion} → {proposal.ProposedVersion} proposed");

    private static string Narrative(MoifWeightProposal proposal, int members, int missing) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{proposal.Rationale} The proposal was computed over {members} recorded cohort member(s){(missing == 0 ? string.Empty : $", {missing} of which resolved to no recorded opportunity")}. It is a proposal only: no stored opportunity score, sub-score or assessment was changed, and the weights in force remain {proposal.FromVersion} until a reviewed contract version replaces them (DEC-115).");
}
