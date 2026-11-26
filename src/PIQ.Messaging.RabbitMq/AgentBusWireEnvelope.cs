using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.Messaging.RabbitMq;

/// <summary>
/// The wire shape of one agent envelope on the broker (<c>WI-0117</c>, <c>DEC-099</c>).
/// </summary>
/// <remarks>
/// <para>
/// PIQ owns this record; it is a transport detail, not a platform contract. It carries every field of
/// <see cref="AgentMessageEnvelope"/> and nothing else: no credential, no capability, no tool name and no write surface.
/// </para>
/// <para>
/// <see cref="Sender"/>, <see cref="Recipient"/> and <see cref="Kind"/> travel as **names**. Numeric enum values would
/// depend on member order and on a serializer's converter policy, and the platform has already been bitten by two
/// serializers disagreeing about a role's name (<c>DEC-019</c>). <see cref="Version"/> exists so a future shape change
/// can be refused by a receiver that does not understand it.
/// </para>
/// </remarks>
public sealed record AgentBusWireEnvelope
{
    /// <summary>Wire contract version this message was written with.</summary>
    public int Version { get; init; }

    /// <summary>Content-derived envelope identity; the receiver re-derives it and refuses a mismatch.</summary>
    public Guid MessageId { get; init; }

    /// <summary>Conversation the message belongs to.</summary>
    public Guid CorrelationId { get; init; }

    /// <summary>Sending role, by enum member name.</summary>
    public string Sender { get; init; } = string.Empty;

    /// <summary>Receiving role, by enum member name.</summary>
    public string Recipient { get; init; } = string.Empty;

    /// <summary>Envelope kind, by enum member name (<c>Request</c> or <c>Response</c>).</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>The request's text, or the response's explanation, on the envelope's own field.</summary>
    public string Input { get; init; } = string.Empty;

    /// <summary>Fingerprint of the recorded fact the answer explains.</summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Opportunity the conversation is about, when it is about one.</summary>
    public Guid? OpportunityId { get; init; }

    /// <summary>The explanation, on a response; null on a request.</summary>
    public string? Text { get; init; }
}
