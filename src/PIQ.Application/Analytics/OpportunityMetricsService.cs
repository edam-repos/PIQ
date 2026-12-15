using System.Text.Json;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// Default <see cref="IOpportunityMetricsService"/> (WI-0025). The arithmetic belongs to
/// <see cref="MoifCompositeCalculator"/>, a pure domain function; this service only loads the recorded facts, applies
/// the recalibration points a caller asks for, and writes the scores together with the assessment that explains them
/// (<c>AGENTS.md</c> §2, DEC-026, DEC-036).
/// </summary>
/// <remarks>
/// The seven sub-scores are never stored as columns: they are a derived view of the evidence, and a column per
/// dimension would invite code to read a sub-score as a fact of its own. Their explanations are stored as JSON on the
/// assessment instead, because an explanation is evidence.
/// </remarks>
public sealed class OpportunityMetricsService : IOpportunityMetricsService
{
    private const string DefaultDetailJson = "[]";

    private static readonly JsonSerializerOptions DetailSerialization = new(JsonSerializerDefaults.Web);

    private readonly IOpportunityMetricsRepository _metrics;
    private readonly IScoringWeightService _weights;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="metrics">Score reads and writes over the system of record.</param>
    /// <param name="weights">The applied weight contract the composite is a mean under (<c>WI-0323</c>).</param>
    /// <param name="timeProvider">Clock for the recorded calculation instant.</param>
    public OpportunityMetricsService(
        IOpportunityMetricsRepository metrics,
        IScoringWeightService weights,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _metrics = metrics;
        _weights = weights;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OpportunityMetricsStateModel?> GetStateAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _metrics.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        if (opportunity is null)
        {
            return null;
        }

        var latest = await _metrics.GetLatestAssessmentAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        var metrics = opportunity.Metrics;

        return new OpportunityMetricsStateModel(
            opportunityId,
            opportunity.Identity.Symbol,
            new OpportunityMetricsStateScoresModel(
                metrics.OpportunityScore,
                metrics.RiskScore,
                metrics.ConfidenceScore,
                metrics.PredictabilityScore,
                metrics.ThesisHealthScore,
                metrics.KnowledgeCompletenessScore,
                metrics.EventSensitivityScore,
                metrics.PortfolioImpactScore),
            latest is null ? null : ToModel(latest));
    }

    /// <inheritdoc />
    public async Task<OpportunityScorecardModel?> ScoreAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _metrics
            .ReadScoringInputsAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            return null;
        }

        var asOf = _timeProvider.GetUtcNow().UtcDateTime;
        var weights = await _weights.GetAsync(cancellationToken).ConfigureAwait(false);
        var composite = MoifCompositeCalculator.Compute(snapshot.ToContext(asOf), weights.Active);

        return new OpportunityScorecardModel(
            opportunityId,
            snapshot.Symbol,
            composite.IsAssessable,
            composite.Scorecard.AvailableCount,
            composite.OpportunityScore,
            composite.RiskScore,
            composite.ConfidenceScore,
            composite.PredictabilityScore,
            composite.EventSensitivityScore,
            composite.ThesisHealthScore,
            composite.Rationale,
            Map(composite.Scorecard));
    }

    /// <inheritdoc />
    public async Task<MetricsAssessmentResult> AssessAsync(
        Guid opportunityId,
        OpportunityScoreAdjustment? adjustment = null,
        CancellationToken cancellationToken = default)
    {
        var requested = adjustment ?? OpportunityScoreAdjustment.None;
        var snapshot = await _metrics
            .ReadScoringInputsAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            return new MetricsAssessmentResult(MetricsAssessmentOutcome.NotFound, null);
        }

        var calculatedAt = _timeProvider.GetUtcNow().UtcDateTime;
        var weights = await _weights.GetAsync(cancellationToken).ConfigureAwait(false);
        var composite = MoifCompositeCalculator.Compute(snapshot.ToContext(calculatedAt), weights.Active);

        var opportunity = await _metrics.FindForUpdateAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        if (opportunity is null)
        {
            return new MetricsAssessmentResult(MetricsAssessmentOutcome.NotFound, null);
        }

        // The composite is reproducible from its fingerprint; the adjustments are recorded beside the scores so a
        // stored number that differs from the composite has a written reason (WI-0029).
        var opportunityScore = Clamp(composite.OpportunityScore + requested.OpportunityPoints);
        var riskScore = Clamp(composite.RiskScore + requested.RiskPoints);
        var confidenceScore = Clamp(composite.ConfidenceScore + requested.ConfidencePoints);

        if (composite.IsAssessable)
        {
            opportunity.Metrics.OpportunityScore = opportunityScore;
            opportunity.Metrics.RiskScore = riskScore;
            opportunity.Metrics.ConfidenceScore = confidenceScore;
            opportunity.Metrics.PredictabilityScore = composite.PredictabilityScore;
            opportunity.Metrics.EventSensitivityScore = composite.EventSensitivityScore;

            if (composite.ThesisHealthScore is { } thesisHealth)
            {
                opportunity.Metrics.ThesisHealthScore = thesisHealth;
            }
        }

        var assessment = new OpportunityMetricAssessment
        {
            AssessmentId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            IsAssessable = composite.IsAssessable,
            OpportunityScore = composite.IsAssessable ? opportunityScore : composite.OpportunityScore,
            RiskScore = composite.IsAssessable ? riskScore : composite.RiskScore,
            ConfidenceScore = composite.IsAssessable ? confidenceScore : composite.ConfidenceScore,
            PredictabilityScore = composite.PredictabilityScore,
            EventSensitivityScore = composite.EventSensitivityScore,
            ThesisHealthScore = composite.ThesisHealthScore,
            AvailableDimensionCount = composite.Scorecard.AvailableCount,
            EvidenceFingerprint = composite.EvidenceFingerprint,
            Rationale = composite.Rationale,
            DimensionDetailJson = Serialize(composite.Scorecard),
            OpportunityAdjustment = requested.OpportunityPoints,
            RiskAdjustment = requested.RiskPoints,
            ConfidenceAdjustment = requested.ConfidencePoints,
            TriggerEventId = requested.TriggerEventId,
            CalculatedAt = calculatedAt,
        };

        await _metrics.AddAssessmentAsync(assessment, cancellationToken).ConfigureAwait(false);

        // The scores and the row that explains them are one unit of work: a number nobody can trace back to its
        // evidence is what this work item exists to prevent (DEC-033).
        await _metrics.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new MetricsAssessmentResult(
            MetricsAssessmentOutcome.Assessed,
            ToModel(assessment));
    }

    private static decimal Clamp(decimal value) => Math.Clamp(value, 0m, 100m);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OpportunityMetricsModel>> GetHistoryAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        var assessments = await _metrics
            .GetAssessmentsAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        return assessments.Select(ToModel).ToArray();
    }

    private static IReadOnlyList<MoifDimensionScoreModel> Map(MoifScorecard scorecard) =>
        scorecard.All
            .Select(subScore => new MoifDimensionScoreModel(
                subScore.Dimension,
                subScore.IsAvailable,
                subScore.Score,
                subScore.Rationale,
                subScore.Evidence))
            .ToArray();

    private static string Serialize(MoifScorecard scorecard) =>
        JsonSerializer.Serialize(
            scorecard.All.Select(subScore => new DimensionDetail(
                subScore.Dimension.ToString(),
                subScore.IsAvailable,
                subScore.Score,
                subScore.Rationale,
                subScore.Evidence)).ToArray(),
            DetailSerialization);

    private static IReadOnlyList<MoifDimensionScoreModel> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            var details = JsonSerializer.Deserialize<DimensionDetail[]>(json, DetailSerialization) ?? [];
            return details
                .Select(detail => new MoifDimensionScoreModel(
                    Enum.TryParse<MoifDimension>(detail.Dimension, ignoreCase: true, out var dimension)
                        ? dimension
                        : MoifDimension.ThesisIntegrity,
                    detail.IsAvailable,
                    detail.Score,
                    detail.Rationale,
                    detail.Evidence ?? []))
                .ToArray();
        }
        catch (JsonException)
        {
            // A row whose detail was written by an older shape must not make the assessment unreadable: the scores
            // and the rationale are the record, the sub-scores are the elaboration.
            return [];
        }
    }

    private static OpportunityMetricsModel ToModel(OpportunityMetricAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        return new OpportunityMetricsModel(
            assessment.AssessmentId,
            assessment.OpportunityId,
            assessment.CalculatedAt,
            assessment.IsAssessable,
            assessment.AvailableDimensionCount,
            assessment.OpportunityScore,
            assessment.RiskScore,
            assessment.ConfidenceScore,
            assessment.PredictabilityScore,
            assessment.EventSensitivityScore,
            assessment.ThesisHealthScore,
            assessment.RiskAdjustment,
            assessment.ConfidenceAdjustment,
            assessment.OpportunityAdjustment,
            assessment.TriggerEventId,
            assessment.Rationale,
            assessment.EvidenceFingerprint,
            Deserialize(assessment.DimensionDetailJson));
    }

    private sealed record DimensionDetail(
        string Dimension,
        bool IsAvailable,
        decimal Score,
        string Rationale,
        IReadOnlyList<string>? Evidence);
}
