using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;

namespace PIQ.AgentEngine.Runtime;

/// <summary>
/// What one turn produced: the row that records it, and the answer addressed back to whoever asked.
/// </summary>
/// <remarks>
/// <see cref="Response"/> is null exactly when <see cref="Record"/> says the turn did not complete — a refused, failed or
/// cancelled turn yields no explanation, and a caller that wants one has to read why there is none rather than receive
/// an empty string that looks like an answer.
/// </remarks>
/// <param name="Record">The audit row for the turn.</param>
/// <param name="Response">The reply envelope, or <c>null</c> when the turn produced no explanation.</param>
public sealed record AgentTurnResult(AgentTurnRecord Record, AgentMessageEnvelope? Response)
{
    /// <summary>Whether the turn produced an explanation.</summary>
    public bool IsCompleted => Record.IsCompleted;
}
