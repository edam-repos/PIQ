namespace PIQ.Application.Analytics;

/// <summary>One recorded expectation, as the API reports the fact that was submitted (WI-0026).</summary>
/// <param name="ExpectationId">Identifier of the recorded row, used to address it when its outcome is recorded.</param>
/// <param name="CreatedDate">Instant the expectation was recorded.</param>
/// <param name="ExpectationType">Measure the expectation is about.</param>
/// <param name="ExpectedValue">Value expected when it was recorded.</param>
/// <param name="ActualValue">Realised value, zero while no outcome is recorded.</param>
/// <param name="Variance">Recorded difference between realised and expected value.</param>
/// <param name="Status">Recorded lifecycle status of the expectation.</param>
public sealed record ExpectationFactModel(
    Guid ExpectationId,
    DateTime CreatedDate,
    string ExpectationType,
    decimal ExpectedValue,
    decimal ActualValue,
    decimal Variance,
    string Status);

/// <summary>One scenario of the range the recorded expectations imply, with its band (WI-0026).</summary>
/// <param name="Value">Central value of the scenario.</param>
/// <param name="LowerBound">Lower edge of the band around <paramref name="Value"/>.</param>
/// <param name="UpperBound">Upper edge of the band around <paramref name="Value"/>.</param>
public sealed record ExpectationBandModel(decimal Value, decimal LowerBound, decimal UpperBound);

/// <summary>
/// A live expectation-governance analysis — what the recorded expectations imply right now, computed without
/// persisting anything (WI-0026).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="IsAssessable">Whether the record could support a scenario range.</param>
/// <param name="ExpectationType">The analysed measure; empty when not assessable.</param>
/// <param name="Anchor">Mean recorded expectation.</param>
/// <param name="Dispersion">One population standard deviation of the recorded values, floored.</param>
/// <param name="Bear">Lower scenario, or <c>null</c> when not assessable.</param>
/// <param name="Base">Central scenario, or <c>null</c> when not assessable.</param>
/// <param name="Bull">Upper scenario, or <c>null</c> when not assessable.</param>
/// <param name="RealisedVariancePercent">Mean realised variance of the resolved expectations, in percent.</param>
/// <param name="ResolvedSharePercent">Share of the analysed expectations whose outcome is recorded.</param>
/// <param name="ExpectationCount">Expectations recorded for the analysed measure.</param>
/// <param name="ResolvedCount">Of those, how many have a recorded outcome.</param>
/// <param name="Rationale">Explanation produced alongside the numbers.</param>
/// <param name="Evidence">The facts the analysis read, plus one line per scenario.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the facts the numbers came from.</param>
public sealed record ExpectationScenarioModel(
    Guid OpportunityId,
    string Symbol,
    bool IsAssessable,
    string ExpectationType,
    decimal Anchor,
    decimal Dispersion,
    ExpectationBandModel? Bear,
    ExpectationBandModel? Base,
    ExpectationBandModel? Bull,
    decimal? RealisedVariancePercent,
    decimal ResolvedSharePercent,
    int ExpectationCount,
    int ResolvedCount,
    string Rationale,
    IReadOnlyList<string> Evidence,
    string EvidenceFingerprint);

/// <summary>A recorded expectation-governance assessment, as the API reports it (WI-0026).</summary>
/// <param name="AssessmentId">Identifier of the recorded row.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="CalculatedAt">Instant the analysis was recorded (UTC).</param>
/// <param name="IsAssessable">Whether the record could support a scenario range when it was analysed.</param>
/// <param name="Anchor">Mean recorded expectation at that instant.</param>
/// <param name="Dispersion">Floored population standard deviation of the recorded values.</param>
/// <param name="Bear">Central value of the lower scenario.</param>
/// <param name="Base">Central value of the central scenario.</param>
/// <param name="Bull">Central value of the upper scenario.</param>
/// <param name="RealisedVariancePercent">Mean realised variance of the resolved expectations, in percent.</param>
/// <param name="ResolvedSharePercent">Share resolved, derived from the stored counts by the documented rule.</param>
/// <param name="ExpectationCount">Expectations recorded for the analysed measure.</param>
/// <param name="ResolvedCount">Of those, how many had a recorded outcome.</param>
/// <param name="Rationale">Explanation recorded alongside the numbers.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the facts the numbers came from.</param>
public sealed record ExpectationAssessmentModel(
    Guid AssessmentId,
    Guid OpportunityId,
    string ExpectationType,
    DateTime CalculatedAt,
    bool IsAssessable,
    decimal Anchor,
    decimal Dispersion,
    decimal? Bear,
    decimal? Base,
    decimal? Bull,
    decimal? RealisedVariancePercent,
    decimal ResolvedSharePercent,
    int ExpectationCount,
    int ResolvedCount,
    string Rationale,
    string EvidenceFingerprint);

/// <summary>
/// What an opportunity's expectation record currently says: the facts that were submitted, the latest recorded
/// assessment, and the two stored scores this analysis reports beside its own without recomputing either (WI-0026).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="ConfidenceScore">Stored evidence-depth score, reused as recorded.</param>
/// <param name="PredictabilityScore">Stored environment-stability score, reused as recorded.</param>
/// <param name="Expectations">The recorded expectations, in the order the analysis reads them.</param>
/// <param name="LatestAssessment">The most recent recorded assessment, if any.</param>
public sealed record ExpectationGovernanceStateModel(
    Guid OpportunityId,
    string Symbol,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<ExpectationFactModel> Expectations,
    ExpectationAssessmentModel? LatestAssessment);

/// <summary>Result of asking for an expectation-governance assessment.</summary>
public enum ExpectationAssessmentOutcome
{
    /// <summary>The scenarios were derived and the assessment was recorded.</summary>
    Assessed,

    /// <summary>No opportunity exists with that identifier.</summary>
    NotFound,
}

/// <summary>Result of an expectation-governance assessment request.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Assessment">The recorded assessment when one was produced.</param>
public sealed record ExpectationAssessmentResult(
    ExpectationAssessmentOutcome Outcome,
    ExpectationAssessmentModel? Assessment);

