using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>One MOIF dimension as the API reports it (WI-0024).</summary>
/// <param name="Dimension">Which of the seven dimensions this is.</param>
/// <param name="IsAvailable">Whether the recorded evidence could score it.</param>
/// <param name="Score">The sub-score in 0–100, zero when unavailable.</param>
/// <param name="Rationale">Why the dimension scored what it scored, or what was missing.</param>
/// <param name="Evidence">The facts the dimension read.</param>
public sealed record MoifDimensionScoreModel(
    MoifDimension Dimension,
    bool IsAvailable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>What the composite calculation concluded at one instant (WI-0025).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="IsAssessable">Whether any dimension could be scored.</param>
/// <param name="AvailableDimensionCount">How many of the seven dimensions the recorded evidence could score.</param>
/// <param name="OpportunityScore">Aggregated opportunity quality 0–100.</param>
/// <param name="RiskScore">Measured downside 0–100, where higher is riskier.</param>
/// <param name="ConfidenceScore">Evidence depth 0–100.</param>
/// <param name="PredictabilityScore">Environment stability 0–100.</param>
/// <param name="EventSensitivityScore">Sensitivity to event impact 0–100.</param>
/// <param name="ThesisHealthScore">Thesis health, when the thesis was assessable.</param>
/// <param name="Rationale">Explanation produced by the calculation.</param>
/// <param name="Dimensions">The seven sub-scores.</param>
public sealed record OpportunityScorecardModel(
    Guid OpportunityId,
    string Symbol,
    bool IsAssessable,
    int AvailableDimensionCount,
    decimal OpportunityScore,
    decimal RiskScore,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal EventSensitivityScore,
    decimal? ThesisHealthScore,
    string Rationale,
    IReadOnlyList<MoifDimensionScoreModel> Dimensions);

/// <summary>A recorded assessment, including the adjustments that were in force (WI-0025, WI-0029).</summary>
/// <param name="AssessmentId">Identifier of the recorded row.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="CalculatedAt">Instant the calculation was recorded (UTC).</param>
/// <param name="IsAssessable">Whether any dimension could be scored.</param>
/// <param name="AvailableDimensionCount">How many of the seven dimensions the evidence could score when this row was recorded.</param>
/// <param name="OpportunityScore">Opportunity score in force after the calculation.</param>
/// <param name="RiskScore">Risk score in force (higher is riskier).</param>
/// <param name="ConfidenceScore">Confidence score in force.</param>
/// <param name="PredictabilityScore">Predictability score in force.</param>
/// <param name="EventSensitivityScore">Event sensitivity in force.</param>
/// <param name="ThesisHealthScore">Thesis health in force, when assessable.</param>
/// <param name="RiskAdjustment">Risk points contributed by a recalibration.</param>
/// <param name="ConfidenceAdjustment">Confidence points contributed by a recalibration.</param>
/// <param name="OpportunityAdjustment">Opportunity points contributed by a recalibration.</param>
/// <param name="TriggerEventId">The event that forced the recalibration, when one did.</param>
/// <param name="Rationale">Explanation produced by the calculation.</param>
/// <param name="EvidenceFingerprint">Digest of the evidence the calculation read.</param>
/// <param name="Dimensions">The seven sub-scores as recorded.</param>
public sealed record OpportunityMetricsModel(
    Guid AssessmentId,
    Guid OpportunityId,
    DateTime CalculatedAt,
    bool IsAssessable,
    int AvailableDimensionCount,
    decimal OpportunityScore,
    decimal RiskScore,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal EventSensitivityScore,
    decimal? ThesisHealthScore,
    decimal RiskAdjustment,
    decimal ConfidenceAdjustment,
    decimal OpportunityAdjustment,
    Guid? TriggerEventId,
    string Rationale,
    string EvidenceFingerprint,
    IReadOnlyList<MoifDimensionScoreModel> Dimensions);

/// <summary>The scores currently stored on the opportunity aggregate.</summary>
/// <param name="OpportunityScore">Stored opportunity score.</param>
/// <param name="RiskScore">Stored risk score (higher is riskier).</param>
/// <param name="ConfidenceScore">Stored confidence score.</param>
/// <param name="PredictabilityScore">Stored predictability score.</param>
/// <param name="ThesisHealthScore">Stored thesis health.</param>
/// <param name="KnowledgeCompletenessScore">Stored knowledge completeness.</param>
/// <param name="EventSensitivityScore">Stored event sensitivity.</param>
/// <param name="PortfolioImpactScore">Stored portfolio impact.</param>
public sealed record OpportunityMetricsStateScoresModel(
    decimal OpportunityScore,
    decimal RiskScore,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal ThesisHealthScore,
    decimal KnowledgeCompletenessScore,
    decimal EventSensitivityScore,
    decimal PortfolioImpactScore);

/// <summary>What an opportunity currently scores, and how it got there.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Metrics">The scores stored on the aggregate.</param>
/// <param name="LatestAssessment">The most recent recorded assessment, if any.</param>
public sealed record OpportunityMetricsStateModel(
    Guid OpportunityId,
    string Symbol,
    OpportunityMetricsStateScoresModel Metrics,
    OpportunityMetricsModel? LatestAssessment);

/// <summary>Points a recalibration asks the composite to move by (WI-0029).</summary>
/// <param name="OpportunityPoints">Points to add to the opportunity score (usually negative).</param>
/// <param name="RiskPoints">Points to add to the risk score (positive means riskier).</param>
/// <param name="ConfidencePoints">Points to add to the confidence score (usually negative).</param>
/// <param name="TriggerEventId">The event that forced the recalibration.</param>
public sealed record OpportunityScoreAdjustment(
    decimal OpportunityPoints,
    decimal RiskPoints,
    decimal ConfidencePoints,
    Guid? TriggerEventId)
{
    /// <summary>An ordinary assessment: no points move.</summary>
    public static OpportunityScoreAdjustment None { get; } = new(0m, 0m, 0m, null);
}

/// <summary>Result of asking for an assessment.</summary>
public enum MetricsAssessmentOutcome
{
    /// <summary>The scores were computed and recorded.</summary>
    Assessed,

    /// <summary>No opportunity exists with that identifier.</summary>
    NotFound,
}

/// <summary>Result of an assessment request.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Assessment">The recorded assessment when one was produced.</param>
public sealed record MetricsAssessmentResult(MetricsAssessmentOutcome Outcome, OpportunityMetricsModel? Assessment);
