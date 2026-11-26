using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Bus;

/// <summary>
/// The distributed transport between agent roles (<c>WI-0116</c>, <c>WI-0117</c>): a PIQ-owned contract that a broker
/// implements, never the other way round.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why an interface rather than a broker type.</b> Application and agent code must not name a transport
/// (<c>AGENTS.md</c> §8, priority 5). The same publisher, the same turn pump and the same collaboration coordinator run
/// over the in-process channels and over RabbitMQ, which is what makes the broker replaceable and the deterministic test
/// path broker-free (<c>DEC-097</c>).
/// </para>
/// <para>
/// <b>Two queues per role, inherited from the in-process topology.</b> A subscription names a role and a
/// <see cref="AgentMessageKind"/>: requests are queued on the recipient's inbox, replies on the recipient's replies queue.
/// One queue would mix a turn with its own answer and turn the answer into a fresh request.
/// </para>
/// <para>
/// <b>Delivery is at-least-once.</b> A transport may deliver an envelope twice; the implementation admits a
/// <see cref="AgentMessageEnvelope.MessageId"/> once per process within a bounded window. That is not a distributed
/// exactly-once claim and this contract does not make one (<c>DEC-097</c>).
/// </para>
/// <para>
/// <b>No credential and no tool call.</b> The envelope carries neither an application token nor a tool name
/// (<c>DEC-099</c>); a message cannot express a write, so the bus cannot become a second path to one.
/// </para>
/// </remarks>
public interface IAgentMessageBus
{
    /// <summary>Stable name of the configured transport, for a log or a health line: <c>inprocess</c> or <c>rabbitmq</c>.</summary>
    string TransportName { get; }

    /// <summary>Whether the transport has been started and has not been stopped.</summary>
    bool IsStarted { get; }

    /// <summary>
    /// Why the transport could not start, or an empty string when it has not failed. A lazy transport reports an empty
    /// reason until the first publish or subscription attempts a connection.
    /// </summary>
    string UnavailableReason { get; }

    /// <summary>
    /// Publishes one envelope to its recipient's queue: a request to the inbox, a reply to the replies queue.
    /// </summary>
    /// <param name="envelope">Envelope to publish; its recipient and kind decide the queue.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the transport accepted the envelope.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="envelope"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The transport is unavailable; the message names the reason.</exception>
    /// <exception cref="ObjectDisposedException">The transport has been disposed.</exception>
    ValueTask PublishAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to one role's queue. Several subscribers compete for the same queue; each envelope is delivered to one
    /// of them.
    /// </summary>
    /// <param name="role">Role whose queue is read.</param>
    /// <param name="kind">Whether the requests (inbox) or the replies are read.</param>
    /// <param name="cancellationToken">Cancellation token; it ends the subscription.</param>
    /// <returns>The envelopes delivered to the queue, in delivery order; a duplicate is dropped.</returns>
    IAsyncEnumerable<AgentMessageEnvelope> SubscribeAsync(
        PiqAgentRole role,
        AgentMessageKind kind,
        CancellationToken cancellationToken = default);
}
