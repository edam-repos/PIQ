using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The permitted moves of the thesis lifecycle (WI-0022, PIQ 01). A pure rule, so the sequence is proven by a
/// unit test rather than by convention, and the entity itself offers no way to jump states (DEC-027).
/// </summary>
/// <remarks>
/// The forward path is <c>Created → Validated → Monitored → Challenged → Adjusted → Monitored …→ Retired</c>.
/// Retirement is always reachable — a thesis can be abandoned at any point — but nothing leaves it, because a
/// retired thesis that starts monitoring again is a new thesis in PIQ's model, not a resurrection.
/// </remarks>
public static class ThesisLifecycleTransitions
{
    private static readonly Dictionary<ThesisLifecycleState, ThesisLifecycleState[]> Allowed =
        new()
        {
            [ThesisLifecycleState.Created] =
                [ThesisLifecycleState.Validated, ThesisLifecycleState.Retired],
            [ThesisLifecycleState.Validated] =
                [ThesisLifecycleState.Monitored, ThesisLifecycleState.Challenged, ThesisLifecycleState.Retired],
            [ThesisLifecycleState.Monitored] =
                [ThesisLifecycleState.Challenged, ThesisLifecycleState.Retired],
            [ThesisLifecycleState.Challenged] =
                [ThesisLifecycleState.Adjusted, ThesisLifecycleState.Retired],
            [ThesisLifecycleState.Adjusted] =
                [ThesisLifecycleState.Monitored, ThesisLifecycleState.Challenged, ThesisLifecycleState.Retired],
            [ThesisLifecycleState.Retired] = [],
        };

    /// <summary>Answers whether one state may follow another.</summary>
    /// <param name="from">Current state.</param>
    /// <param name="to">Requested state.</param>
    /// <returns><c>true</c> when the move is part of the lifecycle sequence.</returns>
    public static bool IsAllowed(ThesisLifecycleState from, ThesisLifecycleState to) =>
        Allowed.TryGetValue(from, out var targets) && Array.IndexOf(targets, to) >= 0;

    /// <summary>Lists the states reachable from one state, in lifecycle order.</summary>
    /// <param name="from">Current state.</param>
    /// <returns>The reachable states; empty for <see cref="ThesisLifecycleState.Retired"/>.</returns>
    public static IReadOnlyList<ThesisLifecycleState> AllowedFrom(ThesisLifecycleState from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];

    /// <summary>
    /// Returns the first state in the canonical sequence that a newly created thesis may enter, so a caller
    /// that only knows the current state does not have to guess the next step.
    /// </summary>
    /// <param name="from">Current state.</param>
    /// <returns>The next forward state, or <c>null</c> when only retirement is available.</returns>
    public static ThesisLifecycleState? NextForwardState(ThesisLifecycleState from) =>
        from switch
        {
            ThesisLifecycleState.Created => ThesisLifecycleState.Validated,
            ThesisLifecycleState.Validated => ThesisLifecycleState.Monitored,
            ThesisLifecycleState.Monitored => ThesisLifecycleState.Challenged,
            ThesisLifecycleState.Challenged => ThesisLifecycleState.Adjusted,
            ThesisLifecycleState.Adjusted => ThesisLifecycleState.Monitored,
            _ => null,
        };
}
