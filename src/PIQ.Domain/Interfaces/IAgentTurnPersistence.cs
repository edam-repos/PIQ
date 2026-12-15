using PIQ.Domain.Search;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// The durable home of the agent-turn history (<c>WAVE-6.2</c>, <c>WI-0033</c>, <c>DEC-045</c>): the search store, so a turn outlives the
/// process that ran it.
/// </summary>
/// <remarks>
/// <para>
/// <b>A persistence seam, not the engine's contract.</b> The engine writes and reads <c>AgentTurnRecord</c>; this interface deals in
/// <see cref="AgentTurnEntry"/> rows so the infrastructure never references the engine and the engine never references the store. The
/// host wires the two together.
/// </para>
/// <para>
/// <b>Newest first, bounded.</b> The reader is a drawer's read: the most recent turns, ordered by the instant they started.
/// </para>
/// </remarks>
public interface IAgentTurnPersistence
{
    /// <summary>Writes one turn, replacing a row with the same identity.</summary>
    /// <param name="entry">The turn to keep.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the row is durable.</returns>
    ValueTask WriteAsync(AgentTurnEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Reads the most recent turns, newest first.</summary>
    /// <param name="take">How many to read; the implementation clamps it to a bounded page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The turns, newest first; empty when none is recorded.</returns>
    ValueTask<IReadOnlyList<AgentTurnEntry>> ReadRecentAsync(
        int take,
        CancellationToken cancellationToken = default);
}
