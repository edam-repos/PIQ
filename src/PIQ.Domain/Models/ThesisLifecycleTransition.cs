namespace PIQ.Domain.Models;

/// <summary>
/// One recorded movement of a thesis through its lifecycle (WI-0022, PIQ 01). A transition without a row here
/// is a defect, so the row is written in the same unit of work as the state change and carries who, when,
/// from, to and why. It is a table of its own rather than part of the thesis aggregate because the thesis's
/// assumption, risk and catalyst collections are owned types that EF rewrites on save — an audit trail kept
/// there would be erased by the next edit (DEC-027).
/// </summary>
public class ThesisLifecycleTransition
{
    /// <summary>Authoritative identifier for the audit row.</summary>
    public Guid TransitionId { get; set; }

    /// <summary>Thesis whose state changed.</summary>
    public Guid ThesisId { get; set; }

    /// <summary>Opportunity the thesis belongs to, denormalised so the trail is queryable without a join.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>State the thesis was in before the transition.</summary>
    public ThesisLifecycleState FromState { get; set; }

    /// <summary>State the thesis moved to.</summary>
    public ThesisLifecycleState ToState { get; set; }

    /// <summary>Why the transition happened. Required: an unexplained state change is not auditable.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Canonical identifier of the human or agent that requested the transition.</summary>
    public Guid ActorPrincipalId { get; set; }

    /// <summary>Display name captured with the identifier, so the trail stays readable after a rename.</summary>
    public string ActorName { get; set; } = string.Empty;

    /// <summary>Instant the transition was recorded (UTC).</summary>
    public DateTime OccurredAt { get; set; }
}

/// <summary>
/// One evaluation of the thesis health score against recorded assumption evidence (WI-0023). The row keeps
/// the score and the fingerprint of the evidence it was computed from, so a score is always reproducible and
/// a later contradiction can be shown to have changed it (DEC-026).
/// </summary>
public class ThesisHealthAssessment
{
    /// <summary>Authoritative identifier for the assessment.</summary>
    public Guid AssessmentId { get; set; }

    /// <summary>Thesis that was assessed.</summary>
    public Guid ThesisId { get; set; }

    /// <summary>Opportunity the thesis belongs to, denormalised for querying.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Health score in effect after the assessment (0-100).</summary>
    public decimal ThesisHealthScore { get; set; }

    /// <summary><c>false</c> when the thesis carries no assumption to evaluate, so no score was derived.</summary>
    public bool IsAssessable { get; set; }

    /// <summary>Whether the assessment demands a human decision before the thesis is trusted again.</summary>
    public bool RequiresHumanReview { get; set; }

    /// <summary>Number of assumptions considered.</summary>
    public int AssumptionCount { get; set; }

    /// <summary>Assumptions whose evidence supports them.</summary>
    public int ValidatedCount { get; set; }

    /// <summary>Assumptions with mixed or incomplete evidence.</summary>
    public int ChallengedCount { get; set; }

    /// <summary>Assumptions the evidence contradicts.</summary>
    public int ContradictedCount { get; set; }

    /// <summary>Assumptions no evidence has been evaluated against.</summary>
    public int UnverifiedCount { get; set; }

    /// <summary>Digest of the assumption states and confidences the score was computed from.</summary>
    public string EvidenceFingerprint { get; set; } = string.Empty;

    /// <summary>Human-readable explanation of the score, produced by the same function that produced it.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>Instant the assessment was recorded (UTC).</summary>
    public DateTime AssessedAt { get; set; }
}
