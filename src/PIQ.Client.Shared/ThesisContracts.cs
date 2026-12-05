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

/// <summary>
/// The body <c>POST /api/thesis</c> accepts (<c>WAVE-3.24</c>, <c>DEC-150</c>): the whole thesis document, because the route
/// replaces the draft rather than patching it. The client builds it from the thesis it read, so the recorded assumptions,
/// risks and catalysts travel through unchanged and a statement edit cannot silently delete one.
/// </summary>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0–100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0–100).</param>
/// <param name="Assumptions">Assumptions to record, unchanged unless the caller edited them.</param>
/// <param name="Risks">Risk factors to record.</param>
/// <param name="Catalysts">Catalysts to record.</param>
public sealed record ThesisSubmission(
    Guid OpportunityId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<ThesisAssumptionSubmission>? Assumptions,
    IReadOnlyList<ThesisRiskSubmission>? Risks,
    IReadOnlyList<ThesisCatalystSubmission>? Catalysts)
{
    /// <summary>
    /// Builds a submission from the thesis as recorded, with a new statement and scores: the recorded children are carried
    /// through with their identifiers, statuses and dates, so the replacement the route performs changes only what the
    /// reader edited.
    /// </summary>
    /// <param name="recorded">The thesis as the client read it.</param>
    /// <param name="thesisStatement">The edited statement.</param>
    /// <param name="confidenceScore">The edited confidence score.</param>
    /// <param name="predictabilityScore">The edited predictability score.</param>
    /// <returns>The submission body.</returns>
    public static ThesisSubmission From(
        RecordedThesis recorded,
        string thesisStatement,
        decimal confidenceScore,
        decimal predictabilityScore)
    {
        ArgumentNullException.ThrowIfNull(recorded);

        return new ThesisSubmission(
            recorded.OpportunityId,
            thesisStatement,
            confidenceScore,
            predictabilityScore,
            recorded.Assumptions
                .Select(assumption => new ThesisAssumptionSubmission(
                    assumption.AssumptionId,
                    assumption.Statement,
                    assumption.ValidationStatus,
                    assumption.ConfidenceScore,
                    assumption.LastEvaluatedDate))
                .ToArray(),
            recorded.Risks
                .Select(risk => new ThesisRiskSubmission(
                    risk.Name,
                    risk.Description,
                    risk.Severity,
                    risk.ProbabilityPercent,
                    risk.Mitigation))
                .ToArray(),
            recorded.Catalysts
                .Select(catalyst => new ThesisCatalystSubmission(
                    catalyst.Name,
                    catalyst.Description,
                    catalyst.ExpectedDate,
                    catalyst.PotentialImpact))
                .ToArray());
    }

    /// <summary>
    /// Builds a submission for an opportunity that holds no thesis yet — the route creates one — with no children, because
    /// there are none to carry.
    /// </summary>
    /// <param name="opportunityId">Opportunity the thesis will belong to.</param>
    /// <param name="thesisStatement">The statement.</param>
    /// <param name="confidenceScore">Confidence score.</param>
    /// <param name="predictabilityScore">Predictability score.</param>
    /// <returns>The submission body.</returns>
    public static ThesisSubmission Draft(
        Guid opportunityId,
        string thesisStatement,
        decimal confidenceScore,
        decimal predictabilityScore) =>
        new(opportunityId, thesisStatement, confidenceScore, predictabilityScore, [], [], []);
}

/// <summary>One assumption in a thesis submission, as the route accepts it.</summary>
/// <param name="AssumptionId">Recorded identifier, or <c>null</c> for a new assumption.</param>
/// <param name="Statement">The assumption as a testable statement.</param>
/// <param name="ValidationStatus">One of Unverified, Validated, Challenged, Contradicted.</param>
/// <param name="ConfidenceScore">Confidence that it holds (0–100).</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated it; required once it is not Unverified.</param>
public sealed record ThesisAssumptionSubmission(
    Guid? AssumptionId,
    string Statement,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? LastEvaluatedDate);

/// <summary>One risk factor in a thesis submission.</summary>
/// <param name="Name">Short name of the risk.</param>
/// <param name="Description">How the risk would affect the thesis.</param>
/// <param name="Severity">One of Low, Moderate, High, Severe.</param>
/// <param name="ProbabilityPercent">Recorded likelihood (0–100).</param>
/// <param name="Mitigation">Monitoring or mitigation approach.</param>
public sealed record ThesisRiskSubmission(
    string Name,
    string Description,
    string Severity,
    decimal ProbabilityPercent,
    string Mitigation);

/// <summary>One catalyst in a thesis submission.</summary>
/// <param name="Name">Short name of the catalyst.</param>
/// <param name="Description">The expected event or development.</param>
/// <param name="ExpectedDate">When it is expected; the catalyst invariant requires one.</param>
/// <param name="PotentialImpact">One of Strong Positive, Positive, Neutral, Negative, Strong Negative.</param>
public sealed record ThesisCatalystSubmission(
    string Name,
    string Description,
    DateTime? ExpectedDate,
    string PotentialImpact);

/// <summary>
/// The body <c>POST /api/thesis/{thesisId}/transitions</c> accepts (<c>WAVE-3.25</c>, <c>DEC-150</c>): the state the reader
/// wants to move to and the reason, which the platform records in the audit trail and refuses to do without.
/// </summary>
/// <param name="TargetState">State to move to; the platform refuses a move its sequence does not allow.</param>
/// <param name="Reason">Why the thesis is moving; recorded with the actor and the transition.</param>
public sealed record ThesisTransitionSubmission(ThesisLifecycleState TargetState, string Reason);

/// <summary>
/// The body <c>POST /api/thesis/{thesisId}/assumptions/evidence</c> accepts (<c>WAVE-3.26</c>, <c>DEC-150</c>): the
/// assumption the evidence applies to, the status it supports, the confidence and when it was evaluated. The platform
/// requires an evaluation date once the status is no longer <c>Unverified</c>.
/// </summary>
/// <param name="AssumptionId">Assumption the evidence applies to.</param>
/// <param name="ValidationStatus">One of Unverified, Validated, Challenged, Contradicted.</param>
/// <param name="ConfidenceScore">Confidence after the evaluation (0–100).</param>
/// <param name="EvaluatedAt">When the evidence was evaluated; the platform defaults it to now when omitted.</param>
public sealed record ThesisEvidenceSubmission(
    Guid AssumptionId,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? EvaluatedAt);
