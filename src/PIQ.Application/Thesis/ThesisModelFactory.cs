using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Builds the API's thesis read model from the recorded aggregate and its audit rows. One factory, so the
/// read, submit, transition and assessment services cannot serve four slightly different shapes of the same
/// thesis.
/// </summary>
internal static class ThesisModelFactory
{
    public static ThesisModel Create(
        InvestmentThesis thesis,
        Guid opportunityId,
        IReadOnlyList<ThesisLifecycleTransition> transitions,
        ThesisHealthAssessment? latestAssessment) =>
        new(
            thesis.ThesisId,
            opportunityId,
            thesis.ThesisStatement,
            thesis.ConfidenceScore,
            thesis.PredictabilityScore,
            thesis.ThesisHealthScore,
            thesis.LifecycleState,
            ThesisLifecycleTransitions.AllowedFrom(thesis.LifecycleState),
            thesis.RequiresHumanReview,
            thesis.LastHealthAssessmentAt,
            thesis.Assumptions.Select(ToModel).ToArray(),
            thesis.Risks.Select(ToModel).ToArray(),
            thesis.Catalysts.Select(ToModel).ToArray(),
            latestAssessment is null ? null : ToModel(latestAssessment),
            transitions.Select(ToModel).ToArray());

    public static ThesisHealthModel ToModel(ThesisHealthAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        return new ThesisHealthModel(
            assessment.AssessmentId,
            assessment.ThesisHealthScore,
            assessment.IsAssessable,
            assessment.RequiresHumanReview,
            assessment.AssumptionCount,
            assessment.ValidatedCount,
            assessment.ChallengedCount,
            assessment.ContradictedCount,
            assessment.UnverifiedCount,
            assessment.EvidenceFingerprint,
            assessment.Rationale,
            assessment.AssessedAt);
    }

    private static ThesisTransitionModel ToModel(ThesisLifecycleTransition transition) =>
        new(
            transition.TransitionId,
            transition.FromState,
            transition.ToState,
            transition.Reason,
            transition.ActorPrincipalId,
            transition.ActorName,
            transition.OccurredAt);

    private static AssumptionModel ToModel(Assumption assumption) =>
        new(
            assumption.AssumptionId,
            assumption.Statement,
            assumption.ValidationStatus,
            assumption.ConfidenceScore,
            assumption.LastEvaluatedDate);

    private static RiskFactorModel ToModel(RiskFactor risk) =>
        new(risk.Name, risk.Description, risk.Severity, risk.ProbabilityPercent, risk.Mitigation);

    private static CatalystModel ToModel(Catalyst catalyst) =>
        new(catalyst.Name, catalyst.Description, catalyst.ExpectedDate, catalyst.PotentialImpact);
}
