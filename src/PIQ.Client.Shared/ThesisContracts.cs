using PIQ.Domain.Models;

namespace PIQ.Client.Shared;

/// <summary>One recorded assumption as the API serves it, with the status and confidence the platform recorded.</summary>
/// <param name="AssumptionId">Assumption identifier.</param>
/// <param name="Statement">The assumption as a testable statement.</param>
/// <param name="ValidationStatus">Recorded validation state: Unverified, Validated, Challenged or Contradicted.</param>
/// <param name="ConfidenceScore">Recorded confidence that it holds (0–100).</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated it, absent when it never was.</param>
public sealed record RecordedAssumption(
    Guid AssumptionId,
    string Statement,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? LastEvaluatedDate);

/// <summary>One recorded risk factor.</summary>
/// <param name="Name">Short name of the risk.</param>
/// <param name="Description">How the risk would affect the thesis.</param>
/// <param name="Severity">Recorded severity classification.</param>
/// <param name="ProbabilityPercent">Recorded likelihood (0–100).</param>
/// <param name="Mitigation">Recorded monitoring or mitigation approach.</param>
public sealed record RecordedRisk(
    string Name,
    string Description,
    string Severity,
    decimal ProbabilityPercent,
    string Mitigation);

/// <summary>One recorded catalyst.</summary>
/// <param name="Name">Short name of the catalyst.</param>
/// <param name="Description">The expected event or development.</param>
/// <param name="ExpectedDate">When it is expected, absent when the record carries no date.</param>
/// <param name="PotentialImpact">Recorded potential impact.</param>
public sealed record RecordedCatalyst(
    string Name,
    string Description,
    DateTime? ExpectedDate,
    string PotentialImpact);

/// <summary>
/// One recorded health assessment. <see cref="IsAssessable"/> is the platform's own answer to "was there anything to
/// assess"; a false here is a recorded fact, never a zero score the client fills in (<c>DEC-044</c>).
/// </summary>
/// <param name="AssessmentId">Assessment identifier.</param>
/// <param name="ThesisHealthScore">Health score in effect after the assessment.</param>
/// <param name="IsAssessable">Whether any assumption existed to evaluate.</param>
/// <param name="RequiresHumanReview">Whether the assessment demands a human decision.</param>
/// <param name="AssumptionCount">Assumptions considered.</param>
/// <param name="ValidatedCount">Assumptions the evidence supports.</param>
/// <param name="ChallengedCount">Assumptions with mixed evidence.</param>
/// <param name="ContradictedCount">Assumptions the evidence contradicts.</param>
/// <param name="UnverifiedCount">Assumptions not yet evaluated.</param>
/// <param name="EvidenceFingerprint">Digest of the evidence the score used.</param>
/// <param name="Rationale">Explanation recorded with the score.</param>
/// <param name="AssessedAt">When the assessment was recorded (UTC).</param>
public sealed record RecordedThesisHealth(
    Guid AssessmentId,
    decimal ThesisHealthScore,
    bool IsAssessable,
    bool RequiresHumanReview,
    int AssumptionCount,
    int ValidatedCount,
    int ChallengedCount,
    int ContradictedCount,
    int UnverifiedCount,
    string EvidenceFingerprint,
    string Rationale,
    DateTime AssessedAt);

/// <summary>One recorded lifecycle transition.</summary>
/// <param name="TransitionId">Audit row identifier.</param>
/// <param name="FromState">State before the transition.</param>
/// <param name="ToState">State after the transition.</param>
/// <param name="Reason">Why the transition happened.</param>
/// <param name="ActorName">Display name recorded with the request.</param>
/// <param name="OccurredAt">When it was recorded (UTC).</param>
public sealed record RecordedThesisTransition(
    Guid TransitionId,
    ThesisLifecycleState FromState,
    ThesisLifecycleState ToState,
    string Reason,
    string ActorName,
    DateTime OccurredAt);

/// <summary>
/// The complete living thesis as <c>GET /api/thesis/{opportunityId}</c> serves it: the rationale, every recorded
/// assumption, risk and catalyst, the latest health assessment and the lifecycle trail.
/// </summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Recorded evidence depth (0–100).</param>
/// <param name="PredictabilityScore">Recorded environment stability (0–100).</param>
/// <param name="ThesisHealthScore">Recorded health (0–100).</param>
/// <param name="LifecycleState">Current lifecycle state, as a name.</param>
/// <param name="AvailableTransitions">States this thesis may move to next.</param>
/// <param name="RequiresHumanReview">Whether the last assessment demands a human decision.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last assessment, absent when none was recorded.</param>
/// <param name="Assumptions">Explicit assumptions.</param>
/// <param name="Risks">Named risk factors.</param>
/// <param name="Catalysts">Expected catalysts.</param>
/// <param name="LatestAssessment">Most recent health assessment, absent when none was recorded.</param>
/// <param name="Transitions">Recorded lifecycle transitions, oldest first.</param>
public sealed record RecordedThesis(
    Guid ThesisId,
    Guid OpportunityId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal ThesisHealthScore,
    ThesisLifecycleState LifecycleState,
    IReadOnlyList<ThesisLifecycleState> AvailableTransitions,
    bool RequiresHumanReview,
    DateTime? LastHealthAssessmentAt,
    IReadOnlyList<RecordedAssumption> Assumptions,
    IReadOnlyList<RecordedRisk> Risks,
    IReadOnlyList<RecordedCatalyst> Catalysts,
    RecordedThesisHealth? LatestAssessment,
    IReadOnlyList<RecordedThesisTransition> Transitions);
