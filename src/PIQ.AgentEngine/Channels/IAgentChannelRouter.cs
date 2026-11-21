using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Channels;

/// <summary>
/// The in-process transport between agent roles: two bounded channels per role, native
/// <c>System.Threading.Channels</c>, no broker (<c>WI-0030</c>, <c>project-specifications.md</c> §5.2).
/// </summary>
/// <remarks>
/// <para>
/// <b>Two queues per role, not one.</b> A role has an <em>inbox</em> of turns it must run and a <em>replies</em> queue of
/// answers to turns it raised. One queue would mix them, and then either the role's dispatcher would execute its own
/// answers as fresh requests — a loop — or the answer would be swallowed by whichever reader arrived first. Splitting
/// them makes "who consumes this" a property of the queue rather than of the consumer (<c>DEC-056</c>).
/// </para>
/// <para>
/// <b>Every queue is bounded, and full means wait.</b> Dropping an envelope is a lost agent turn that nothing reports;
/// a waiting producer is visible the moment a role stops draining its inbox. The bound is
/// <c>PIQ:Agents:Channels:Capacity</c>, so a runaway producer cannot exhaust memory.
/// </para>
/// </remarks>
public interface IAgentChannelRouter
{
    /// <summary>Envelopes each queue holds before its producers wait.</summary>
    int Capacity { get; }

    /// <summary>
    /// Queues an envelope: a <see cref="AgentMessageKind.Request"/> on its recipient's inbox, a
    /// <see cref="AgentMessageKind.Response"/> on its recipient's replies queue.
    /// </summary>
    /// <param name="envelope">Message to deliver.</param>
    /// <param name="cancellationToken">Cancellation token; a producer that gives up waiting is cancelled cleanly.</param>
    /// <exception cref="ArgumentNullException"><paramref name="envelope"/> is null.</exception>
    /// <exception cref="System.Threading.Channels.ChannelClosedException">The destination queue is completed.</exception>
    ValueTask EnqueueAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default);

    /// <summary>Reads the turns <paramref name="role"/> must run, in the order they were queued.</summary>
    /// <param name="role">Role whose inbox to drain.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The role's queued requests; the sequence ends when the inbox is completed.</returns>
    IAsyncEnumerable<AgentMessageEnvelope> ReadRequestsAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the answers addressed to <paramref name="role"/>, in the order they were queued.</summary>
    /// <param name="role">Role whose replies queue to drain.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The role's queued answers; the sequence ends when the replies queue is completed.</returns>
    IAsyncEnumerable<AgentMessageEnvelope> ReadRepliesAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Turns waiting on <paramref name="role"/>'s inbox right now; a bound, not an estimate.</summary>
    /// <param name="role">Role whose inbox to measure.</param>
    /// <returns>The number of queued requests, at most <see cref="Capacity"/>.</returns>
    int QueuedRequests(PiqAgentRole role);

    /// <summary>Answers waiting on <paramref name="role"/>'s replies queue right now.</summary>
    /// <param name="role">Role whose replies queue to measure.</param>
    /// <returns>The number of queued answers, at most <see cref="Capacity"/>.</returns>
    int QueuedReplies(PiqAgentRole role);

    /// <summary>Whether <paramref name="role"/>'s queues still accept envelopes.</summary>
    /// <param name="role">Role whose queues to inspect.</param>
    /// <returns><c>false</c> once the role's queues have been completed.</returns>
    bool IsAccepting(PiqAgentRole role);

    /// <summary>
    /// Completes every queue, so a draining reader finishes instead of waiting for a message that will never come.
    /// Safe to call twice; envelopes already queued stay readable.
    /// </summary>
    void CompleteAll();
}
