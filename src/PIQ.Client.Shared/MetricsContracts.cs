using PIQ.Domain.Analytics;

namespace PIQ.Client.Shared;

/// <summary>
/// One MOIF dimension as <c>GET /api/opportunities/{id}/metrics/dimensions</c> returns it. <see cref="Score"/> is the
/// platform's recorded sub-score; when <see cref="IsAvailable"/> is false it carries no number at all and
/// <see cref="Rationale"/> says what was missing (<c>DEC-035</c>).
/// </summary>
/// <param name="Dimension">Which of the seven dimensions this is, as a name.</param>
/// <param name="IsAvailable">Whether the recorded evidence could score it.</param>
/// <param name="Score">Recorded sub-score in 0–100; meaningless when the dimension is unavailable.</param>
/// <param name="Rationale">The platform's explanation of the score, or of the missing input.</param>
/// <param name="Evidence">The recorded facts the dimension read.</param>
public sealed record MoifDimensionScore(
    MoifDimension Dimension,
    bool IsAvailable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>
/// The live scorecard of one opportunity, as the API computes it without recording anything. The client draws this
/// and never re-derives it: the composite is the platform's answer and <see cref="AvailableDimensionCount"/> is the
/// platform's count, not a tally the view keeps (<c>DEC-035</c>, <c>DEC-067</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="IsAssessable">Whether any dimension could be scored.</param>
/// <param name="AvailableDimensionCount">How many of the seven dimensions the recorded evidence could score.</param>
/// <param name="OpportunityScore">Recorded opportunity score 0–100.</param>
/// <param name="RiskScore">Recorded downside 0–100, higher is riskier.</param>
/// <param name="ConfidenceScore">Recorded evidence depth 0–100.</param>
/// <param name="PredictabilityScore">Recorded environment stability 0–100.</param>
/// <param name="EventSensitivityScore">Recorded event sensitivity 0–100.</param>
/// <param name="ThesisHealthScore">Recorded thesis health, absent when the thesis was not assessable.</param>
/// <param name="Rationale">The platform's explanation of the composite.</param>
/// <param name="Dimensions">The seven sub-scores, in the platform's dimension order.</param>
public sealed record OpportunityScorecard(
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
    IReadOnlyList<MoifDimensionScore> Dimensions);

/// <summary>The scores stored on the opportunity aggregate, as recorded.</summary>
/// <param name="OpportunityScore">Stored opportunity score.</param>
/// <param name="RiskScore">Stored risk score (higher is riskier).</param>
/// <param name="ConfidenceScore">Stored confidence score.</param>
/// <param name="PredictabilityScore">Stored predictability score.</param>
/// <param name="ThesisHealthScore">Stored thesis health.</param>
/// <param name="KnowledgeCompletenessScore">Stored knowledge completeness.</param>
/// <param name="EventSensitivityScore">Stored event sensitivity.</param>
/// <param name="PortfolioImpactScore">Stored portfolio impact.</param>
public sealed record RecordedMetricScores(
    decimal OpportunityScore,
    decimal RiskScore,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal ThesisHealthScore,
    decimal KnowledgeCompletenessScore,
    decimal EventSensitivityScore,
    decimal PortfolioImpactScore);

/// <summary>One recorded composite assessment, with the evidence fingerprint that names the facts it read.</summary>
/// <param name="AssessmentId">Identifier of the recorded row.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="CalculatedAt">Instant the calculation was recorded (UTC).</param>
/// <param name="IsAssessable">Whether any dimension could be scored.</param>
/// <param name="AvailableDimensionCount">How many dimensions the evidence could score when the row was written.</param>
/// <param name="OpportunityScore">Opportunity score in force after the calculation.</param>
/// <param name="RiskScore">Risk score in force.</param>
/// <param name="ConfidenceScore">Confidence score in force.</param>
/// <param name="PredictabilityScore">Predictability score in force.</param>
/// <param name="EventSensitivityScore">Event sensitivity in force.</param>
/// <param name="ThesisHealthScore">Thesis health in force, when assessable.</param>
/// <param name="RiskAdjustment">Risk points a recalibration contributed.</param>
/// <param name="ConfidenceAdjustment">Confidence points a recalibration contributed.</param>
/// <param name="OpportunityAdjustment">Opportunity points a recalibration contributed.</param>
/// <param name="TriggerEventId">The event that forced the recalibration, when one did.</param>
/// <param name="Rationale">The platform's explanation of the calculation.</param>
/// <param name="EvidenceFingerprint">Digest of the evidence the calculation read.</param>
/// <param name="Dimensions">The seven sub-scores as recorded with the assessment.</param>
public sealed record RecordedMetricsAssessment(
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
    IReadOnlyList<MoifDimensionScore> Dimensions);

/// <summary>What an opportunity currently scores, and the last assessment that explains it.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Metrics">The scores stored on the aggregate.</param>
/// <param name="LatestAssessment">The most recent recorded assessment, absent when none was recorded.</param>
public sealed record OpportunityMetricsState(
    Guid OpportunityId,
    string Symbol,
    RecordedMetricScores Metrics,
    RecordedMetricsAssessment? LatestAssessment);
