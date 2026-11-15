using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Orchestration contract for the thesis lifecycle state machine (WI-0022). The only way a thesis changes state:
/// the sequence is checked against <see cref="PIQ.Domain.Analytics.ThesisLifecycleTransitions"/>, the invariants
/// are re-checked on the way into <see cref="ThesisLifecycleState.Validated"/>, and the transition and its audit
/// row are written together or not at all (DEC-027).
/// </summary>
public interface IThesisLifecycleService
{
    /// <summary>Moves a thesis to a new lifecycle state and records who, when, from, to and why.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="targetState">Requested state.</param>
    /// <param name="reason">Why the thesis is moving. Required: an unexplained state change is a defect.</param>
    /// <param name="actor">Caller performing the transition.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored thesis, or <c>null</c> when the thesis does not exist.</returns>
    /// <exception cref="PIQ.Domain.Analytics.ThesisLifecycleException">The sequence does not allow the move.</exception>
    /// <exception cref="PIQ.Domain.Analytics.ThesisValidationException">
    /// The move needs a complete thesis (entering <see cref="ThesisLifecycleState.Validated"/>) and it is not one.
    /// </exception>
    Task<ThesisModel?> TransitionAsync(
        Guid thesisId,
        ThesisLifecycleState targetState,
        string reason,
        ThesisActor actor,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded lifecycle audit trail of a thesis, oldest first.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The transitions, or an empty list when none were recorded.</returns>
    Task<IReadOnlyList<ThesisTransitionModel>> GetHistoryAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default);
}
