using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Default <see cref="IThesisLifecycleService"/> (WI-0022). The state machine lives here rather than on the
/// entity because the audit row has to be written in the same unit of work as the state change: an entity that
/// could move itself would make the trail optional.
/// </summary>
public sealed class ThesisLifecycleService : IThesisLifecycleService
{
    private const int AssessmentHistoryCount = 1;

    private readonly IThesisRepository _theses;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="theses">Thesis reads and writes, including the audit trail.</param>
    /// <param name="timeProvider">Clock for the recorded transition instant.</param>
    public ThesisLifecycleService(IThesisRepository theses, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(theses);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _theses = theses;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ThesisModel?> TransitionAsync(
        Guid thesisId,
        ThesisLifecycleState targetState,
        string reason,
        ThesisActor actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ThesisValidationException(["A lifecycle transition must state why it happened."]);
        }

        var thesis = await _theses.FindByIdAsync(thesisId, cancellationToken).ConfigureAwait(false);
        if (thesis is null)
        {
            return null;
        }

        var fromState = thesis.LifecycleState;

        if (!ThesisLifecycleTransitions.IsAllowed(fromState, targetState))
        {
            throw new ThesisLifecycleException(fromState, targetState);
        }

        // Entering Validated is the moment the thesis becomes accountable, so the invariants are re-checked
        // against what is actually stored — not against what a caller claims it submitted.
        if (targetState == ThesisLifecycleState.Validated)
        {
            var violations = ThesisInvariants.ValidateForValidation(thesis);
            if (violations.Count > 0)
            {
                throw new ThesisValidationException(violations);
            }
        }

        var occurredAt = _timeProvider.GetUtcNow().UtcDateTime;
        var opportunityId = await _theses.GetOpportunityIdAsync(thesisId, cancellationToken).ConfigureAwait(false);

        thesis.LifecycleState = targetState;

        await _theses
            .AddTransitionAsync(
                new ThesisLifecycleTransition
                {
                    TransitionId = Guid.NewGuid(),
                    ThesisId = thesis.ThesisId,
                    OpportunityId = opportunityId ?? Guid.Empty,
                    FromState = fromState,
                    ToState = targetState,
                    Reason = reason.Trim(),
                    ActorPrincipalId = actor.PrincipalId,
                    ActorName = actor.Name,
                    OccurredAt = occurredAt,
                },
                cancellationToken)
            .ConfigureAwait(false);

        // One SaveChanges: the state and its audit row commit together, so a state the trail cannot explain is
        // never persisted.
        await _theses.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var transitions = await _theses.GetTransitionsAsync(thesis.ThesisId, cancellationToken).ConfigureAwait(false);
        var assessments = await _theses
            .GetAssessmentsAsync(thesis.ThesisId, AssessmentHistoryCount, cancellationToken)
            .ConfigureAwait(false);

        return ThesisModelFactory.Create(
            thesis,
            opportunityId ?? Guid.Empty,
            transitions,
            assessments.FirstOrDefault());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisTransitionModel>> GetHistoryAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default)
    {
        var transitions = await _theses.GetTransitionsAsync(thesisId, cancellationToken).ConfigureAwait(false);

        return transitions
            .Select(transition => new ThesisTransitionModel(
                transition.TransitionId,
                transition.FromState,
                transition.ToState,
                transition.Reason,
                transition.ActorPrincipalId,
                transition.ActorName,
                transition.OccurredAt))
            .ToArray();
    }
}
