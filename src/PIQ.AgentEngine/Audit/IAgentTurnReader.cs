namespace PIQ.AgentEngine.Audit;

/// <summary>
/// Reads the turns the engine recorded (<c>WAVE-6.1</c>, <c>WI-0306</c>): the reader-facing half of the audit seam, so the agent
/// drawer can show what a role answered instead of an empty panel.
/// </summary>
/// <remarks>
/// <para>
/// <b>A read seam, not a second writer.</b> The writer stays <see cref="IAgentTurnAuditSink"/>; this contract exists because a reader
/// and a writer are different questions, and the in-process sink can answer both without the engine gaining a hosting dependency.
/// The durable home (<c>WI-0033</c>) implements this contract when it arrives.
/// </para>
/// <para>
/// <b>Newest first.</b> A drawer reads the most recent turns, so ordering is part of the contract rather than the caller's
/// responsibility.
/// </para>
/// </remarks>
public interface IAgentTurnReader
{
    /// <summary>Reads the recorded turns, newest first.</summary>
    /// <param name="take">How many to read; the implementation clamps it to a bounded page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The turns, newest first; empty when nothing was recorded.</returns>
    ValueTask<IReadOnlyList<AgentTurnRecord>> ReadRecentAsync(
        int take,
        CancellationToken cancellationToken = default);
}
