using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// Default <see cref="IExpectationGovernanceService"/> (WI-0026). The arithmetic belongs to
/// <see cref="ExpectationGovernanceCalculator"/>, a pure domain function; this service loads the recorded facts,
/// hands them to it once, and writes the assessment that explains the result. Confidence and predictability are
/// read off the stored metrics and passed through — they belong to evidence depth and environment stability, and
/// recomputing them here would give one number two owners (<c>AGENTS.md</c> §2, DEC-026, DEC-033).
/// </summary>
public sealed class ExpectationGovernanceService : IExpectationGovernanceService
{
    private readonly IExpectationGovernanceRepository _repository;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="repository">Reads the recorded facts and stages the assessment.</param>
    /// <param name="timeProvider">Clock for the recorded calculation instant.</param>
    public ExpectationGovernanceService(
        IExpectationGovernanceRepository repository,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _repository = repository;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ExpectationGovernanceStateModel?> GetStateAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _repository.ReadAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        if (snapshot is null)
        {
            return null;
        }

        return new ExpectationGovernanceStateModel(
            snapshot.OpportunityId,
            snapshot.Symbol,
            snapshot.ConfidenceScore,
            snapshot.PredictabilityScore,
            snapshot.Expectations.Select(ToFact).ToArray(),
            snapshot.LatestAssessment is null ? null : ToModel(snapshot.LatestAssessment));
    }

    /// <inheritdoc />
    public async Task<ExpectationScenarioModel?> PreviewAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _repository.ReadAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        if (snapshot is null)
        {
            return null;
        }

        var result = ExpectationGovernanceCalculator.Compute(snapshot.Expectations.Select(recorded => recorded.Record).ToArray());

        return new ExpectationScenarioModel(
            snapshot.OpportunityId,
            snapshot.Symbol,
            result.IsAssessable,
            result.ExpectationType,
            result.Anchor,
            result.Dispersion,
            Band(result.Bear),
            Band(result.Base),
            Band(result.Bull),
            result.RealisedVariancePercent,
            result.ResolvedSharePercent,
            result.ExpectationCount,
            result.ResolvedCount,
            result.Rationale,
            result.Evidence,
            result.EvidenceFingerprint);
    }

    /// <inheritdoc />
    public async Task<ExpectationAssessmentResult> AssessAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _repository.ReadAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        if (snapshot is null)
        {
            return new ExpectationAssessmentResult(ExpectationAssessmentOutcome.NotFound, null);
        }

        var result = ExpectationGovernanceCalculator.Compute(snapshot.Expectations.Select(recorded => recorded.Record).ToArray());

        var assessment = new ExpectationScenarioAssessment
        {
            AssessmentId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            ExpectationType = result.ExpectationType,
            IsAssessable = result.IsAssessable,
            Anchor = result.Anchor,
            Dispersion = result.Dispersion,
            Bear = result.Bear?.Value,
            Base = result.Base?.Value,
            Bull = result.Bull?.Value,
            RealisedVariancePercent = result.RealisedVariancePercent,
            ExpectationCount = result.ExpectationCount,
            ResolvedCount = result.ResolvedCount,
            EvidenceFingerprint = result.EvidenceFingerprint,
            Rationale = result.Rationale,
            CalculatedAt = _timeProvider.GetUtcNow().UtcDateTime,
        };

        await _repository.AddAssessmentAsync(assessment, cancellationToken).ConfigureAwait(false);

        // The assessment row is the whole write: the analysis derives scenarios, it does not move the composite
        // scores, so no other aggregate is touched (WI-0026).
        await _repository.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ExpectationAssessmentResult(
            ExpectationAssessmentOutcome.Assessed,
            ToModel(assessment));
    }

    private static ExpectationFactModel ToFact(RecordedExpectation recorded)
    {
        ArgumentNullException.ThrowIfNull(recorded);

        var record = recorded.Record;

        return new ExpectationFactModel(
            recorded.ExpectationId,
            record.CreatedDate,
            record.ExpectationType,
            record.ExpectedValue,
            record.ActualValue,
            record.Variance,
            record.Status);
    }

    private static ExpectationBandModel? Band(ExpectationScenario? scenario) =>
        scenario is null ? null : new ExpectationBandModel(scenario.Value, scenario.LowerBound, scenario.UpperBound);

    private static ExpectationAssessmentModel ToModel(ExpectationScenarioAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        return new ExpectationAssessmentModel(
            assessment.AssessmentId,
            assessment.OpportunityId,
            assessment.ExpectationType,
            assessment.CalculatedAt,
            assessment.IsAssessable,
            assessment.Anchor,
            assessment.Dispersion,
            assessment.Bear,
            assessment.Base,
            assessment.Bull,
            assessment.RealisedVariancePercent,
            ResolvedShare(assessment.ResolvedCount, assessment.ExpectationCount),
            assessment.ExpectationCount,
            assessment.ResolvedCount,
            assessment.Rationale,
            assessment.EvidenceFingerprint);
    }

    /// <summary>
    /// The resolved share of a recorded assessment, derived from its stored counts by the same rule the calculation
    /// uses. It is a read-side restatement of two numbers the row already holds, not a new fact.
    /// </summary>
    private static decimal ResolvedShare(int resolvedCount, int expectationCount) =>
        expectationCount <= 0
            ? 0m
            : Math.Round((decimal)resolvedCount * 100m / expectationCount, 2, MidpointRounding.AwayFromZero);
}
