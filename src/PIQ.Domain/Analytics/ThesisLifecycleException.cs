using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Raised when a caller asks for a lifecycle move the sequence does not allow — for example
/// <c>Created → Monitored</c>, or any move out of <see cref="ThesisLifecycleState.Retired"/>. The requested
/// move is never applied and no audit row is written. The API maps it to <c>409 Conflict</c>: the request is
/// well formed, but the thesis is not in a state that permits it.
/// </summary>
public sealed class ThesisLifecycleException : Exception
{
    /// <summary>Creates the exception for a rejected transition.</summary>
    /// <param name="fromState">State the thesis is in.</param>
    /// <param name="toState">State that was requested.</param>
    public ThesisLifecycleException(ThesisLifecycleState fromState, ThesisLifecycleState toState)
        : base(
            $"A thesis cannot move from '{fromState}' to '{toState}'. Allowed from '{fromState}': " +
            string.Join(", ", ThesisLifecycleTransitions.AllowedFrom(fromState)) + ".")
    {
        FromState = fromState;
        ToState = toState;
    }

    /// <summary>State the thesis is in.</summary>
    public ThesisLifecycleState FromState { get; }

    /// <summary>State that was requested.</summary>
    public ThesisLifecycleState ToState { get; }
}
