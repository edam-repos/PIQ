namespace PIQ.AgentEngine.Audit;

/// <summary>
/// Where an agent turn is recorded (<c>WI-0030</c>, <c>DEC-055</c>).
/// </summary>
/// <remarks>
/// <para>
/// A seam rather than a table, deliberately. The row's shape is decided here — role, model id, request, response and
/// evidence fingerprints, duration — and its durable home is not this work item: the agent-turn history is a fact the
/// Digital Investment Memory indexes rather than copies (<c>DEC-045</c>), so <c>WI-0033</c> provides the writer over
/// PostgreSQL and this contract does not change when it does.
/// </para>
/// <para>
/// The in-process sink shipped today keeps the turn visible to a test and to a log; it is not a claim that turns are
/// persisted.
/// </para>
/// </remarks>
public interface IAgentTurnAuditSink
{
    /// <summary>Records one completed, failed, refused or cancelled turn.</summary>
    /// <param name="record">The turn record to keep.</param>
    /// <param name="cancellationToken">Cancellation token; a record is written even for a cancelled turn.</param>
    /// <returns>A task that completes when the record has been handed over.</returns>
    ValueTask RecordAsync(AgentTurnRecord record, CancellationToken cancellationToken = default);
}
