using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// One thesis that needs a human decision (WI-0076), projected at the database so the queue is a query rather than
/// a scan of every thesis. The projection carries what a reviewer acts on — which opportunity, how bad the score is,
/// why it is flagged — and nothing they would have to open the thesis to find out.
/// </summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="OpportunityId">Opportunity the thesis belongs to.</param>
/// <param name="Symbol">Ticker of the opportunity, empty when identity was never collected.</param>
/// <param name="ThesisStatement">The rationale, so the queue is readable without a second call.</param>
/// <param name="ThesisHealthScore">Health score currently recorded against the thesis.</param>
/// <param name="RequiresHumanReview">Whether the last assessment raised the review flag.</param>
/// <param name="LifecycleState">Current lifecycle state.</param>
/// <param name="ContradictedCount">Assumptions contradicted in the latest assessment.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last assessment, <c>null</c> when never assessed.</param>
public sealed record ThesisReviewCandidate(
    Guid ThesisId,
    Guid OpportunityId,
    string Symbol,
    string ThesisStatement,
    decimal ThesisHealthScore,
    bool RequiresHumanReview,
    ThesisLifecycleState LifecycleState,
    int ContradictedCount,
    DateTime? LastHealthAssessmentAt);
