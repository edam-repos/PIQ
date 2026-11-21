using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Every recorded fact an expectation-governance analysis reads for one opportunity (WI-0026), in one snapshot: the
/// stored metrics the analysis reports beside its own numbers, the expectation records themselves and the latest
/// assessment already recorded.
/// </summary>
/// <remarks>
/// The two scores are carried rather than recomputed: confidence is evidence depth and predictability is environment
/// stability, and neither belongs to this analysis (<see cref="EvidenceDepthCalculator"/>,
/// <see cref="PredictabilityCalculator"/>). Passing them through keeps one number with one owner.
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="ConfidenceScore">Evidence-depth score stored on the opportunity, read and never recomputed here.</param>
/// <param name="PredictabilityScore">Environment-stability score stored on the opportunity, likewise reused.</param>
/// <param name="Expectations">Recorded expectations with their identifiers, ordered by their recorded facts.</param>
/// <param name="LatestAssessment">Most recently recorded scenario assessment, or <c>null</c> when none exists.</param>
public sealed record ExpectationGovernanceSnapshot(
    Guid OpportunityId,
    string Symbol,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<RecordedExpectation> Expectations,
    ExpectationScenarioAssessment? LatestAssessment);
