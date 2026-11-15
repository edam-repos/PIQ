namespace PIQ.Domain.Models;

/// <summary>
/// One recorded authoring change of a thesis body (WI-0074 refined as WI-0078). A lifecycle transition answers
/// "who decided the thesis is now challenged"; this row answers "who last changed what the thesis says". They are
/// different questions, so they are different tables: the transition trail is about state, this one is about
/// content (<c>DEC-032</c>).
/// </summary>
/// <remarks>
/// The row stores a digest per section rather than a copy of the text: the thesis itself is the record of what it
/// says, and duplicating the statement here would create a second version of the truth that could drift. The
/// digests are enough to prove that a change happened, to say which sections changed, and to detect a resubmission
/// that changed nothing.
/// </remarks>
public class ThesisContentRevision
{
    /// <summary>Authoritative identifier for the revision row.</summary>
    public Guid RevisionId { get; set; }

    /// <summary>Thesis whose content changed.</summary>
    public Guid ThesisId { get; set; }

    /// <summary>Opportunity the thesis belongs to, denormalised so the trail is queryable without a join.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Canonical identifier of the caller that made the change.</summary>
    public Guid ActorPrincipalId { get; set; }

    /// <summary>Display name captured with the identifier, so the trail stays readable after a rename.</summary>
    public string ActorName { get; set; } = string.Empty;

    /// <summary>Instant the revision was recorded (UTC).</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>Digest of the thesis statement as submitted.</summary>
    public string StatementFingerprint { get; set; } = string.Empty;

    /// <summary>Digest of the ordered assumption statements, statuses and confidences.</summary>
    public string AssumptionsFingerprint { get; set; } = string.Empty;

    /// <summary>Digest of the ordered risk factors.</summary>
    public string RisksFingerprint { get; set; } = string.Empty;

    /// <summary>Digest of the ordered catalysts.</summary>
    public string CatalystsFingerprint { get; set; } = string.Empty;

    /// <summary>Which sections this revision changed, in fixed order; <c>created</c> for the first one.</summary>
    public string ChangeSummary { get; set; } = string.Empty;

    /// <summary>Assumptions recorded with this revision.</summary>
    public int AssumptionCount { get; set; }

    /// <summary>Risk factors recorded with this revision.</summary>
    public int RiskCount { get; set; }

    /// <summary>Catalysts recorded with this revision.</summary>
    public int CatalystCount { get; set; }
}
