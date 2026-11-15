namespace PIQ.Domain.Models;

/// <summary>
/// The six states of a living investment thesis (PIQ 01 lifecycle, WI-0022):
/// <c>Created → Validated → Monitored → Challenged → Adjusted → Retired</c>.
/// The state is a stored fact, not a derived one: every value is reached through an audited transition
/// (<see cref="PIQ.Domain.Analytics.ThesisLifecycleTransitions"/>) and never assigned by a caller.
/// </summary>
public enum ThesisLifecycleState
{
    /// <summary>Recorded from an ingested opportunity; the rationale is not yet validated.</summary>
    Created = 0,

    /// <summary>Statement and explicit assumptions are complete enough to be held accountable.</summary>
    Validated = 1,

    /// <summary>Assumptions are being tracked against incoming evidence.</summary>
    Monitored = 2,

    /// <summary>Evidence contradicts one or more assumptions; a human must decide.</summary>
    Challenged = 3,

    /// <summary>The thesis was changed in response to a challenge and is being re-validated.</summary>
    Adjusted = 4,

    /// <summary>Terminal: the thesis no longer governs the position.</summary>
    Retired = 5,
}
