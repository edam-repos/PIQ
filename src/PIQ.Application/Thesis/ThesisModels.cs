using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Who is making a thesis change. The identity comes from the authenticated principal, so an audit row names a
/// real caller rather than a service account (WI-0022).
/// </summary>
/// <param name="PrincipalId">Canonical principal identifier.</param>
/// <param name="Name">Display name captured at the time of the change.</param>
public sealed record ThesisActor(Guid PrincipalId, string Name)
{
    /// <summary>The actor recorded when a change is made by the platform itself, not by a caller.</summary>
    public static ThesisActor System { get; } = new(Guid.Empty, "PIQ.System");
}

/// <summary>One assumption in a thesis submission.</summary>
/// <param name="AssumptionId">Existing assumption identifier, or <c>null</c> for a new assumption.</param>
/// <param name="Statement">The assumption as a testable statement.</param>
/// <param name="ValidationStatus">One of <see cref="AssumptionValidationStatus"/>.</param>
/// <param name="ConfidenceScore">Confidence that the assumption holds (0-100).</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated the assumption, required once evaluated.</param>
public sealed record AssumptionDraft(
    Guid? AssumptionId,
    string Statement,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? LastEvaluatedDate);

/// <summary>One risk factor in a thesis submission.</summary>
/// <param name="Name">Short name of the risk.</param>
/// <param name="Description">How the risk would affect the thesis.</param>
/// <param name="Severity">One of <see cref="RiskSeverity"/>.</param>
/// <param name="ProbabilityPercent">Estimated likelihood (0-100).</param>
/// <param name="Mitigation">Monitoring or mitigation approach.</param>
public sealed record RiskFactorDraft(
    string Name,
    string Description,
    string Severity,
    decimal ProbabilityPercent,
    string Mitigation);

/// <summary>One catalyst in a thesis submission.</summary>
/// <param name="Name">Short name of the catalyst.</param>
/// <param name="Description">The expected event or development.</param>
/// <param name="ExpectedDate">When it is expected, required by the catalyst invariant.</param>
/// <param name="PotentialImpact">One of <see cref="CatalystImpact"/>.</param>
public sealed record CatalystDraft(
    string Name,
    string Description,
    DateTime? ExpectedDate,
    string PotentialImpact);

/// <summary>A complete thesis submission, replacing the recorded rationale and its explicit evidence.</summary>
/// <param name="OpportunityId">Opportunity whose thesis is being submitted.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0-100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0-100).</param>
/// <param name="Assumptions">Explicit assumptions; the thesis replaces the recorded set with this one.</param>
/// <param name="Risks">Named risk factors.</param>
/// <param name="Catalysts">Expected catalysts.</param>
public sealed record ThesisDraft(
    Guid OpportunityId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<AssumptionDraft> Assumptions,
    IReadOnlyList<RiskFactorDraft> Risks,
    IReadOnlyList<CatalystDraft> Catalysts)
{
    /// <summary>
    /// Validates the submission against every thesis invariant, returning all violations at once.
    /// </summary>
    /// <returns>Violations; empty when the submission is acceptable.</returns>
    public IReadOnlyList<string> Validate()
    {
        var violations = ThesisInvariants.ValidateStatement(ThesisStatement).ToList();

        if (ConfidenceScore is < 0m or > 100m)
        {
            violations.Add("Thesis confidence must be between 0 and 100.");
        }

        if (PredictabilityScore is < 0m or > 100m)
        {
            violations.Add("Thesis predictability must be between 0 and 100.");
        }

        foreach (var assumption in Assumptions)
        {
            violations.AddRange(
                ThesisInvariants.Validate(
                    new Assumption
                    {
                        AssumptionId = assumption.AssumptionId ?? Guid.Empty,
                        Statement = assumption.Statement,
                        ValidationStatus = assumption.ValidationStatus,
                        ConfidenceScore = assumption.ConfidenceScore,
                        LastEvaluatedDate = assumption.LastEvaluatedDate,
                    }));
        }

        foreach (var risk in Risks)
        {
            violations.AddRange(
                ThesisInvariants.Validate(
                    new RiskFactor
                    {
                        Name = risk.Name,
                        Description = risk.Description,
                        Severity = risk.Severity,
                        ProbabilityPercent = risk.ProbabilityPercent,
                        Mitigation = risk.Mitigation,
                    }));
        }

        foreach (var catalyst in Catalysts)
        {
            violations.AddRange(
                ThesisInvariants.Validate(
                    new Catalyst
                    {
                        Name = catalyst.Name,
                        Description = catalyst.Description,
                        ExpectedDate = catalyst.ExpectedDate,
                        PotentialImpact = catalyst.PotentialImpact,
                    }));
        }

        return violations;
    }
}

/// <summary>Read model of one assumption.</summary>
/// <param name="AssumptionId">Assumption identifier.</param>
/// <param name="Statement">The assumption as a testable statement.</param>
/// <param name="ValidationStatus">Validation state.</param>
/// <param name="ConfidenceScore">Confidence that it holds (0-100).</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated it.</param>
public sealed record AssumptionModel(
    Guid AssumptionId,
    string Statement,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? LastEvaluatedDate);

/// <summary>Read model of one risk factor.</summary>
/// <param name="Name">Short name of the risk.</param>
/// <param name="Description">How the risk would affect the thesis.</param>
/// <param name="Severity">Severity classification.</param>
/// <param name="ProbabilityPercent">Estimated likelihood (0-100).</param>
/// <param name="Mitigation">Mitigation approach.</param>
public sealed record RiskFactorModel(
    string Name,
    string Description,
    string Severity,
    decimal ProbabilityPercent,
    string Mitigation);

/// <summary>Read model of one catalyst.</summary>
/// <param name="Name">Short name of the catalyst.</param>
/// <param name="Description">The expected event or development.</param>
/// <param name="ExpectedDate">When it is expected.</param>
/// <param name="PotentialImpact">Expected impact on the thesis.</param>
public sealed record CatalystModel(
    string Name,
    string Description,
    DateTime? ExpectedDate,
    string PotentialImpact);

/// <summary>Read model of one recorded lifecycle transition (WI-0022).</summary>
/// <param name="TransitionId">Audit row identifier.</param>
/// <param name="FromState">State before the transition.</param>
/// <param name="ToState">State after the transition.</param>
/// <param name="Reason">Why the transition happened.</param>
/// <param name="ActorPrincipalId">Who requested it.</param>
/// <param name="ActorName">Display name recorded with the request.</param>
/// <param name="OccurredAt">When it was recorded (UTC).</param>
public sealed record ThesisTransitionModel(
    Guid TransitionId,
    ThesisLifecycleState FromState,
    ThesisLifecycleState ToState,
    string Reason,
    Guid ActorPrincipalId,
    string ActorName,
    DateTime OccurredAt);

/// <summary>Read model of one recorded health assessment (WI-0023).</summary>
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
/// <param name="Rationale">Explanation produced with the score.</param>
/// <param name="AssessedAt">When the assessment was recorded (UTC).</param>
public sealed record ThesisHealthModel(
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

/// <summary>The complete living thesis as the API serves it.</summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0-100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0-100).</param>
/// <param name="ThesisHealthScore">Whether the recorded assumptions are holding (0-100).</param>
/// <param name="LifecycleState">Current lifecycle state.</param>
/// <param name="AvailableTransitions">States this thesis may move to next.</param>
/// <param name="RequiresHumanReview">Whether the last assessment demands a human decision.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last assessment.</param>
/// <param name="Assumptions">Explicit assumptions.</param>
/// <param name="Risks">Named risk factors.</param>
/// <param name="Catalysts">Expected catalysts.</param>
/// <param name="LatestAssessment">Most recent health assessment, when one was recorded.</param>
/// <param name="Transitions">Recorded lifecycle transitions, oldest first.</param>
public sealed record ThesisModel(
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
    IReadOnlyList<AssumptionModel> Assumptions,
    IReadOnlyList<RiskFactorModel> Risks,
    IReadOnlyList<CatalystModel> Catalysts,
    ThesisHealthModel? LatestAssessment,
    IReadOnlyList<ThesisTransitionModel> Transitions);

/// <summary>Read model of one recorded content revision (WI-0078).</summary>
/// <param name="RevisionId">Revision row identifier.</param>
/// <param name="ActorPrincipalId">Who made the change.</param>
/// <param name="ActorName">Display name recorded with the change.</param>
/// <param name="OccurredAt">When the change was recorded (UTC).</param>
/// <param name="ChangeSummary">Which sections changed, in fixed order.</param>
/// <param name="AssumptionCount">Assumptions recorded with the revision.</param>
/// <param name="RiskCount">Risk factors recorded with the revision.</param>
/// <param name="CatalystCount">Catalysts recorded with the revision.</param>
public sealed record ThesisContentRevisionModel(
    Guid RevisionId,
    Guid ActorPrincipalId,
    string ActorName,
    DateTime OccurredAt,
    string ChangeSummary,
    int AssumptionCount,
    int RiskCount,
    int CatalystCount);

/// <summary>
/// One entry of the review queue (WI-0076): a thesis whose recorded assessment demands a human decision, with
/// everything a reviewer needs to triage it without opening each thesis in turn.
/// </summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="Symbol">Ticker of the opportunity.</param>
/// <param name="ThesisStatement">The rationale, so the queue is readable on its own.</param>
/// <param name="ThesisHealthScore">Health score currently recorded.</param>
/// <param name="RequiresHumanReview">Whether the review flag stands.</param>
/// <param name="LifecycleState">Current lifecycle state.</param>
/// <param name="ContradictedCount">Assumptions the latest assessment found contradicted.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last assessment.</param>
public sealed record ThesisReviewItemModel(
    Guid ThesisId,
    Guid OpportunityId,
    string Symbol,
    string ThesisStatement,
    decimal ThesisHealthScore,
    bool RequiresHumanReview,
    ThesisLifecycleState LifecycleState,
    int ContradictedCount,
    DateTime? LastHealthAssessmentAt);

