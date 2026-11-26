using PIQ.AgentEngine.Collaboration;

namespace PIQ.AgentEngine.Audit;

/// <summary>
/// Where a completed negotiation is recorded (<c>WI-0125</c>, <c>DEC-101</c>).
/// </summary>
/// <remarks>
/// The same seam pattern as <see cref="IAgentTurnAuditSink"/>: the shape of the row is decided here, and its durable home
/// is a later item. The turn rows already say which roles ran; this row says what the platform concluded about whether
/// they answered about the same recorded evidence, and it is written for every status, including
/// <see cref="AgentConsensusStatus.NoQuorum"/>.
/// </remarks>
public interface IAgentCollaborationAuditSink
{
    /// <summary>Records one negotiation outcome.</summary>
    /// <param name="outcome">The outcome to keep.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the record has been handed over.</returns>
    ValueTask RecordAsync(AgentCollaborationOutcome outcome, CancellationToken cancellationToken = default);
}
