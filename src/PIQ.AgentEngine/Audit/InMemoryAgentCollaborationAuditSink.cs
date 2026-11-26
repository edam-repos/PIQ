using System.Collections.Concurrent;
using PIQ.AgentEngine.Collaboration;

namespace PIQ.AgentEngine.Audit;

/// <summary>
/// The default <see cref="IAgentCollaborationAuditSink"/>: keeps every outcome in memory, in order, so a test and a
/// single-process host can see what the platform concluded without a store (<c>WI-0125</c>).
/// </summary>
public sealed class InMemoryAgentCollaborationAuditSink : IAgentCollaborationAuditSink
{
    private readonly ConcurrentQueue<AgentCollaborationOutcome> _outcomes = new();

    /// <summary>Every negotiation recorded so far, oldest first.</summary>
    public IReadOnlyList<AgentCollaborationOutcome> Outcomes => _outcomes.ToArray();

    /// <inheritdoc />
    public ValueTask RecordAsync(AgentCollaborationOutcome outcome, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        _outcomes.Enqueue(outcome);

        return ValueTask.CompletedTask;
    }
}
