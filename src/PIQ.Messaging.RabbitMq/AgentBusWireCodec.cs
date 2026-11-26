using System.Globalization;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.Messaging.RabbitMq;

/// <summary>
/// Maps a PIQ envelope to and from its wire shape (<c>WI-0117</c>, <c>DEC-099</c>).
/// </summary>
/// <remarks>
/// The codec is the whole serializer decision: roles and kinds are converted to and from their enum member names here,
/// explicitly, so no serializer setting (Newtonsoft, System.Text.Json, a naming policy or an enum converter) can change
/// what crosses the wire. On receive it delegates the content check to
/// <see cref="AgentMessageEnvelope.TryRestore"/>, so a tampered identity is refused instead of executed.
/// </remarks>
public static class AgentBusWireCodec
{
    /// <summary>The only wire version this build writes and accepts.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Projects an envelope onto the wire shape.</summary>
    /// <param name="envelope">Envelope to project.</param>
    /// <returns>The wire message a broker carries.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="envelope"/> is null.</exception>
    public static AgentBusWireEnvelope ToWire(AgentMessageEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        return new AgentBusWireEnvelope
        {
            Version = CurrentVersion,
            MessageId = envelope.MessageId,
            CorrelationId = envelope.CorrelationId,
            Sender = envelope.Sender.ToString(),
            Recipient = envelope.Recipient.ToString(),
            Kind = envelope.Kind.ToString(),
            Input = envelope.Input,
            EvidenceFingerprint = envelope.EvidenceFingerprint,
            OpportunityId = envelope.OpportunityId,
            Text = envelope.Text,
        };
    }

    /// <summary>
    /// Restores an envelope from the wire shape, refusing a version it does not know, a role or kind that is not a
    /// member name, and an identity that does not describe the message's content.
    /// </summary>
    /// <param name="wire">Wire message a consumer received.</param>
    /// <param name="envelope">The restored envelope when every check passed.</param>
    /// <param name="reason">Why the message was refused, when it was.</param>
    /// <returns><c>true</c> when the message is a well-formed agent envelope.</returns>
    public static bool TryToEnvelope(
        AgentBusWireEnvelope? wire,
        out AgentMessageEnvelope envelope,
        out string reason)
    {
        envelope = null!;
        reason = string.Empty;

        if (wire is null)
        {
            reason = "The broker delivered no message body.";
            return false;
        }

        if (wire.Version != CurrentVersion)
        {
            reason = string.Create(
                CultureInfo.InvariantCulture,
                $"The message declares wire version {wire.Version}; this build understands version {CurrentVersion} only.");
            return false;
        }

        if (!TryParseName(wire.Sender, out PiqAgentRole sender) ||
            !TryParseName(wire.Recipient, out PiqAgentRole recipient))
        {
            reason = "The message names an agent role the platform does not define.";
            return false;
        }

        if (!TryParseName(wire.Kind, out AgentMessageKind kind))
        {
            reason = "The message names a kind the platform does not define.";
            return false;
        }

        return AgentMessageEnvelope.TryRestore(
            wire.MessageId,
            wire.CorrelationId,
            sender,
            recipient,
            kind,
            wire.Input,
            wire.EvidenceFingerprint,
            wire.OpportunityId,
            wire.Text,
            out envelope,
            out reason);
    }

    private static bool TryParseName<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = default;

        // Enum.TryParse accepts a numeric string; requiring the canonical member name keeps the wire vocabulary closed
        // and independent of member order.
        return !string.IsNullOrWhiteSpace(value) &&
               Enum.TryParse(value, ignoreCase: false, out parsed) &&
               Enum.IsDefined(parsed) &&
               string.Equals(parsed.ToString(), value, StringComparison.Ordinal);
    }
}
