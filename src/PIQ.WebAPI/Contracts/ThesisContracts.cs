using PIQ.Domain.Models;

namespace PIQ.WebAPI.Contracts;

/// <summary>
/// Request body for a complete thesis submission (WI-0021). It mirrors the application's
/// <c>ThesisDraft</c> rather than the entity: the wire contract is the API's, and a canonical model change must
/// not silently change it.
/// </summary>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0-100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0-100).</param>
/// <param name="Assumptions">Explicit assumptions behind the thesis.</param>
/// <param name="Risks">Named risk factors.</param>
/// <param name="Catalysts">Expected catalysts.</param>
public sealed record ThesisSubmissionRequest(
    Guid OpportunityId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    IReadOnlyList<AssumptionRequest>? Assumptions,
    IReadOnlyList<RiskFactorRequest>? Risks,
    IReadOnlyList<CatalystRequest>? Catalysts);

/// <summary>One assumption in a thesis submission.</summary>
/// <param name="AssumptionId">Existing assumption identifier when the caller is updating one, otherwise null.</param>
/// <param name="Statement">The assumption as a testable statement.</param>
/// <param name="ValidationStatus">One of Unverified, Validated, Challenged, Contradicted.</param>
/// <param name="ConfidenceScore">Confidence that the assumption holds (0-100).</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated it; required once it is no longer Unverified.</param>
public sealed record AssumptionRequest(
    Guid? AssumptionId,
    string Statement,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? LastEvaluatedDate);

/// <summary>One risk factor in a thesis submission.</summary>
/// <param name="Name">Short name of the risk.</param>
/// <param name="Description">How the risk would affect the thesis.</param>
/// <param name="Severity">One of Low, Moderate, High, Severe.</param>
/// <param name="ProbabilityPercent">Estimated likelihood (0-100).</param>
/// <param name="Mitigation">Monitoring or mitigation approach.</param>
public sealed record RiskFactorRequest(
    string Name,
    string Description,
    string Severity,
    decimal ProbabilityPercent,
    string Mitigation);

/// <summary>One catalyst in a thesis submission.</summary>
/// <param name="Name">Short name of the catalyst.</param>
/// <param name="Description">The expected event or development.</param>
/// <param name="ExpectedDate">When it is expected; required by the catalyst invariant.</param>
/// <param name="PotentialImpact">One of Strong Positive, Positive, Neutral, Negative, Strong Negative.</param>
public sealed record CatalystRequest(
    string Name,
    string Description,
    DateTime? ExpectedDate,
    string PotentialImpact);

/// <summary>Request body for a lifecycle transition (WI-0022).</summary>
/// <param name="TargetState">State the caller wants the thesis to move to.</param>
/// <param name="Reason">Why the thesis is moving; recorded in the audit trail and required.</param>
public sealed record ThesisTransitionRequest(ThesisLifecycleState TargetState, string Reason);

/// <summary>
/// Request body for recording the outcome of evaluating one assumption against new evidence (WI-0023).
/// </summary>
/// <param name="AssumptionId">Assumption the evidence applies to.</param>
/// <param name="ValidationStatus">Status the evidence supports.</param>
/// <param name="ConfidenceScore">Confidence after the evaluation (0-100).</param>
/// <param name="EvaluatedAt">When the evidence was evaluated; defaults to now when omitted.</param>
public sealed record AssumptionEvidenceRequest(
    Guid AssumptionId,
    string ValidationStatus,
    decimal ConfidenceScore,
    DateTime? EvaluatedAt);
