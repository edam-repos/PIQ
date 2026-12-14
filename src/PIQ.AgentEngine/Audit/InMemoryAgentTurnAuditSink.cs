using System.Collections.Concurrent;

namespace PIQ.AgentEngine.Audit;

/// <summary>
/// The default <see cref="IAgentTurnAuditSink"/>: keeps every turn in memory, in the order it happened, so a test and a
/// single-process host can see what the engine did without a store (<c>WI-0030</c>).
/// </summary>
/// <remarks>
/// Registered as a singleton, so it must be safe for the several roles that may run turns at once: the queue is
/// concurrent and <see cref="Records"/> returns a snapshot rather than a live view. Nothing here is persisted — the
/// durable writer arrives with the memory repository (<c>WI-0033</c>, <c>DEC-045</c>).
/// </remarks>
public sealed class InMemoryAgentTurnAuditSink : IAgentTurnAuditSink, IAgentTurnReader
{
    private readonly ConcurrentQueue<AgentTurnRecord> _records = new();

    /// <summary>Every turn recorded so far, oldest first.</summary>
    public IReadOnlyList<AgentTurnRecord> Records => _records.ToArray();

    /// <summary>Most turns one read serves, so a drawer cannot ask the process for a whole history.</summary>
    public const int MaximumTake = 100;

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<AgentTurnRecord>> ReadRecentAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var size = Math.Clamp(take, 1, MaximumTake);

        IReadOnlyList<AgentTurnRecord> recent = _records
            .Reverse()
            .Take(size)
            .ToArray();

        return ValueTask.FromResult(recent);
    }

    /// <inheritdoc />
    public ValueTask RecordAsync(AgentTurnRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        _records.Enqueue(record);

        return ValueTask.CompletedTask;
    }
}
