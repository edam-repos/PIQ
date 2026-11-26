using System.Runtime.CompilerServices;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Bus;

/// <summary>
/// The default <see cref="IAgentMessageBus"/>: an adapter over the bounded per-role channels (<c>WI-0116</c>), so the
/// publisher, the pump and the collaboration coordinator run with no broker at all.
/// </summary>
/// <remarks>
/// <para>
/// This is deliberately a decorator rather than a replacement. The channels were written and tested first
/// (<c>WI-0030</c>), and their two-queue topology, capacity and waiting-when-full behaviour are the transport contract
/// the broker implements too (<c>DEC-097</c>). Adopting them behind the bus keeps the deterministic test path broker-free
/// and makes "which transport" a configuration fact.
/// </para>
/// <para>
/// Duplicate suppression is applied on the subscription, not on the publish: the envelope's identity is what a receive
/// path admits once, and the same ledger and the same window are used by the RabbitMQ transport.
/// </para>
/// </remarks>
public sealed class InProcessAgentMessageBus : IAgentMessageBus
{
    private readonly IAgentChannelRouter _router;
    private readonly AgentMessageLedger _ledger;

    /// <summary>Creates the adapter.</summary>
    /// <param name="router">The bounded channels that carry the envelopes.</param>
    /// <param name="ledger">Bounded duplicate window shared with every subscription of this process.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public InProcessAgentMessageBus(IAgentChannelRouter router, AgentMessageLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(router);
        ArgumentNullException.ThrowIfNull(ledger);

        _router = router;
        _ledger = ledger;
    }

    /// <inheritdoc />
    public string TransportName => "inprocess";

    /// <inheritdoc />
    public bool IsStarted => true;

    /// <inheritdoc />
    public string UnavailableReason => string.Empty;

    /// <inheritdoc />
    public ValueTask PublishAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        return _router.EnqueueAsync(envelope, cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<AgentMessageEnvelope> SubscribeAsync(
        PiqAgentRole role,
        AgentMessageKind kind,
        CancellationToken cancellationToken = default) =>
        FilterAsync(
            kind == AgentMessageKind.Request
                ? _router.ReadRequestsAsync(role, cancellationToken)
                : _router.ReadRepliesAsync(role, cancellationToken),
            cancellationToken);

    private async IAsyncEnumerable<AgentMessageEnvelope> FilterAsync(
        IAsyncEnumerable<AgentMessageEnvelope> source,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var envelope in source.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (_ledger.TryAdmit(envelope.MessageId))
            {
                yield return envelope;
            }
        }
    }
}
