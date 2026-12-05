namespace PIQ.Client.Shared;

/// <summary>One recorded expectation, as <c>GET /api/opportunities/{id}/expectations</c> reports the submitted fact.</summary>
/// <param name="ExpectationId">Identifier of the recorded row.</param>
/// <param name="CreatedDate">Instant the expectation was recorded.</param>
/// <param name="ExpectationType">Measure the expectation is about.</param>
/// <param name="ExpectedValue">Value expected when it was recorded.</param>
/// <param name="ActualValue">Realised value the platform recorded.</param>
/// <param name="Variance">Recorded difference between realised and expected value.</param>
/// <param name="Status">Recorded lifecycle status of the expectation.</param>
public sealed record RecordedExpectation(
    Guid ExpectationId,
    DateTime CreatedDate,
    string ExpectationType,
    decimal ExpectedValue,
    decimal ActualValue,
    decimal Variance,
    string Status);

/// <summary>
/// A recorded expectation-governance assessment: the bands the recorded expectations supported when it was written.
/// The bands travel as recorded; the client never derives one (<c>DEC-042</c>).
/// </summary>
/// <param name="AssessmentId">Identifier of the recorded row.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="ExpectationType">The analysed measure.</param>
/// <param name="CalculatedAt">Instant the analysis was recorded (UTC).</param>
/// <param name="IsAssessable">Whether the record could support a scenario range.</param>
/// <param name="Anchor">Recorded mean expectation.</param>
/// <param name="Dispersion">Recorded floored standard deviation.</param>
/// <param name="Bear">Recorded lower scenario, absent when the record could not support a range.</param>
/// <param name="Base">Recorded central scenario, absent when the record could not support a range.</param>
/// <param name="Bull">Recorded upper scenario, absent when the record could not support a range.</param>
/// <param name="RealisedVariancePercent">Recorded realised variance, absent when nothing has resolved.</param>
/// <param name="ResolvedSharePercent">Recorded share of expectations whose outcome resolved.</param>
/// <param name="ExpectationCount">Expectations recorded for the analysed measure.</param>
/// <param name="ResolvedCount">Of those, how many have a recorded outcome.</param>
/// <param name="Rationale">Explanation recorded alongside the numbers.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the facts the numbers came from.</param>
public sealed record RecordedExpectationAssessment(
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
/// What an opportunity's expectation record currently says: the submitted facts, the stored confidence and
/// predictability scores and the latest recorded assessment, all as recorded.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="ConfidenceScore">Stored evidence-depth score.</param>
/// <param name="PredictabilityScore">Stored environment-stability score.</param>
/// <param name="Expectations">The recorded expectations.</param>
/// <param name="LatestAssessment">The most recent recorded assessment, absent when none was recorded.</param>
public sealed record ExpectationGovernanceState(
    Guid OpportunityId,
    string Symbol,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<RecordedExpectation> Expectations,
    RecordedExpectationAssessment? LatestAssessment);

/// <summary>
/// The body <c>POST /api/opportunities/{opportunityId}/expectations</c> accepts (<c>WAVE-3.26</c>, <c>DEC-150</c>): the
/// measure and the value. The platform records the instant, the open status and (later) the variance; the client derives
/// nothing.
/// </summary>
/// <param name="ExpectationType">Measure the expectation is about, for example <c>Revenue</c>.</param>
/// <param name="ExpectedValue">Value expected.</param>
public sealed record ExpectationSubmission(string ExpectationType, decimal ExpectedValue);

/// <summary>
/// The body <c>POST /api/opportunities/{opportunityId}/expectations/{expectationId}/outcome</c> accepts
/// (<c>WAVE-3.26</c>, <c>DEC-150</c>): the realised value, from which the platform records the variance and the status.
/// </summary>
/// <param name="ActualValue">Value realised.</param>
public sealed record ExpectationOutcome(decimal ActualValue);
