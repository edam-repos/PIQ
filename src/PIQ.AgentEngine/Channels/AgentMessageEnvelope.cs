using System.Globalization;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Channels;

/// <summary>What one envelope between two agent roles is: a request for a turn, or the answer to one.</summary>
public enum AgentMessageKind
{
    /// <summary>A role asks another role to look at something and explain it.</summary>
    Request = 0,

    /// <summary>The recipient's answer, addressed back to the sender of the request.</summary>
    Response = 1,
}

/// <summary>
/// The typed envelope the in-process channels carry: who is asking, who is being asked, which conversation it belongs
/// to and what evidence the answer is attached to (<c>WI-0030</c>).
/// </summary>
/// <remarks>
/// <para>
/// The envelope is the bounded-channel contract, so it carries identity rather than a loose object: a
/// <see cref="CorrelationId"/> that survives the reply, a <see cref="MessageId"/> derived from the content (a replay of
/// the same request is recognisable as the same message), and the <see cref="EvidenceFingerprint"/> of the recorded
/// fact the explanation will describe (<c>DEC-036</c>). There is no clock on the envelope and no clock in its
/// fingerprint (<c>DEC-039</c>).
/// </para>
/// <para>
/// The envelope deliberately has no field for a score, a target price, a position or an order: an agent that cannot
/// express a write in the message cannot get one routed (<c>WI-0032</c>).
/// </para>
/// </remarks>
public sealed record AgentMessageEnvelope
{
    /// <summary>Identity of this message, derived from its content rather than from its instant.</summary>
    public required Guid MessageId { get; init; }

    /// <summary>Conversation the message belongs to; the reply repeats it so a turn can be followed end to end.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>Role that raised the message.</summary>
    public required PiqAgentRole Sender { get; init; }

    /// <summary>Role the message is addressed to; the channel it is queued on is this role's.</summary>
    public required PiqAgentRole Recipient { get; init; }

    /// <summary>Whether this is a request for a turn or the answer to one.</summary>
    public required AgentMessageKind Kind { get; init; }

    /// <summary>The request's text, or the response's explanation.</summary>
    public required string Input { get; init; }

    /// <summary>Fingerprint of the recorded fact the answer explains; empty when nothing recorded is being explained.</summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Opportunity the conversation is about, when it is about one.</summary>
    public Guid? OpportunityId { get; init; }

    /// <summary>The explanation, on a <see cref="AgentMessageKind.Response"/>; null on a request.</summary>
    public string? Text { get; init; }

    /// <summary>Digest of the whole envelope, content and kind, never the clock (<c>DEC-039</c>).</summary>
    public string Fingerprint => AgentFingerprint.Digest(
        string.Create(
            CultureInfo.InvariantCulture,
            $"agent-message|{Kind}|{Sender}|{Recipient}|{EvidenceFingerprint}|{Input}|{Text ?? string.Empty}"));

    /// <summary>Raises a request from one role to another.</summary>
    /// <param name="sender">Role asking.</param>
    /// <param name="recipient">Role being asked; must differ from <paramref name="sender"/>.</param>
    /// <param name="correlationId">Conversation the request belongs to; must not be empty.</param>
    /// <param name="input">What the recipient is being asked to explain.</param>
    /// <param name="evidenceFingerprint">Fingerprint of the recorded fact the answer will be attached to.</param>
    /// <param name="opportunityId">Opportunity the conversation is about, when it is about one.</param>
    /// <returns>The request envelope, with an identity derived from its content.</returns>
    /// <exception cref="ArgumentException">
    /// The input is blank, the correlation is empty, or the two roles are the same — a role messaging itself is a loop
    /// in the topology, not a conversation.
    /// </exception>
    public static AgentMessageEnvelope Request(
        PiqAgentRole sender,
        PiqAgentRole recipient,
        Guid correlationId,
        string input,
        string evidenceFingerprint = "",
        Guid? opportunityId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);
        EnsureDistinctRoles(sender, recipient, correlationId);

        var kind = AgentMessageKind.Request;

        return new AgentMessageEnvelope
        {
            MessageId = Identity(sender, recipient, correlationId, kind, input, evidenceFingerprint),
            CorrelationId = correlationId,
            Sender = sender,
            Recipient = recipient,
            Kind = kind,
            Input = input,
            EvidenceFingerprint = evidenceFingerprint,
            OpportunityId = opportunityId,
        };
    }

    /// <summary>Answers a request with what the recipient produced.</summary>
    /// <param name="request">The request being answered.</param>
    /// <param name="response">The model answer; its text becomes the envelope's explanation.</param>
    /// <returns>The response envelope, addressed back to the request's sender and carrying the same correlation.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The supplied envelope is not a request.</exception>
    public static AgentMessageEnvelope Reply(AgentMessageEnvelope request, AgentModelResponse response)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(response);

        if (request.Kind != AgentMessageKind.Request)
        {
            throw new ArgumentException("Only a request can be answered.", nameof(request));
        }

        var sender = request.Recipient;
        var recipient = request.Sender;
        var kind = AgentMessageKind.Response;

        return new AgentMessageEnvelope
        {
            MessageId = Identity(sender, recipient, request.CorrelationId, kind, response.Text, request.EvidenceFingerprint),
            CorrelationId = request.CorrelationId,
            Sender = sender,
            Recipient = recipient,
            Kind = kind,
            Input = request.Input,
            EvidenceFingerprint = request.EvidenceFingerprint,
            OpportunityId = request.OpportunityId,
            Text = response.Text,
        };
    }

    /// <summary>
    /// Rebuilds an envelope that arrived over a transport and verifies that its identity still describes its content
    /// (<c>WI-0117</c>, <c>DEC-099</c>).
    /// </summary>
    /// <remarks>
    /// A transport cannot be trusted to preserve identity, and a broker message carries no credential. The
    /// <see cref="MessageId"/> is content-derived, so the receiver recomputes it: a tampered recipient, correlation or
    /// answer produces a different digest and the envelope is refused rather than executed. The kind decides which field
    /// the identity covers — a request's input, a response's text — exactly as the two factories derive it.
    /// </remarks>
    /// <param name="messageId">Identity the transport delivered.</param>
    /// <param name="correlationId">Conversation the message belongs to.</param>
    /// <param name="sender">Role that raised the message.</param>
    /// <param name="recipient">Role the message is addressed to.</param>
    /// <param name="kind">Whether this is a request or an answer.</param>
    /// <param name="input">The request's text, carried on both kinds.</param>
    /// <param name="evidenceFingerprint">Fingerprint of the recorded fact the answer explains.</param>
    /// <param name="opportunityId">Opportunity the conversation is about, when it is about one.</param>
    /// <param name="text">The answer, on a response only.</param>
    /// <param name="envelope">The restored envelope when every check passed.</param>
    /// <param name="reason">Why the envelope was refused, when it was.</param>
    /// <returns><c>true</c> when the envelope is well formed and its identity matches its content.</returns>
    public static bool TryRestore(
        Guid messageId,
        Guid correlationId,
        PiqAgentRole sender,
        PiqAgentRole recipient,
        AgentMessageKind kind,
        string input,
        string evidenceFingerprint,
        Guid? opportunityId,
        string? text,
        out AgentMessageEnvelope envelope,
        out string reason)
    {
        envelope = null!;
        reason = string.Empty;

        if (!Enum.IsDefined(sender) || !Enum.IsDefined(recipient))
        {
            reason = "The message names an agent role the platform does not define.";
            return false;
        }

        if (!Enum.IsDefined(kind))
        {
            reason = "The message names a kind the platform does not define.";
            return false;
        }

        if (messageId == Guid.Empty)
        {
            reason = "The message has no identity, so a duplicate could not be recognised.";
            return false;
        }

        if (correlationId == Guid.Empty)
        {
            reason = "The message has no correlation identifier, so a reply could not be followed back to its request.";
            return false;
        }

        if (sender == recipient)
        {
            reason = "The message addresses the role that sent it; a role that queues work for itself feeds its own turn loop.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            reason = "The message carries no input text.";
            return false;
        }

        if (kind == AgentMessageKind.Response && string.IsNullOrWhiteSpace(text))
        {
            reason = "The response carries no explanation.";
            return false;
        }

        if (kind == AgentMessageKind.Request && !string.IsNullOrWhiteSpace(text))
        {
            reason = "A request carries no answer text.";
            return false;
        }

        var computed = kind == AgentMessageKind.Request
            ? Identity(sender, recipient, correlationId, kind, input, evidenceFingerprint)
            : Identity(sender, recipient, correlationId, kind, text!, evidenceFingerprint);

        if (computed != messageId)
        {
            reason = "The message identity does not describe its content; the envelope was altered or replayed with another body.";
            return false;
        }

        envelope = new AgentMessageEnvelope
        {
            MessageId = messageId,
            CorrelationId = correlationId,
            Sender = sender,
            Recipient = recipient,
            Kind = kind,
            Input = input,
            EvidenceFingerprint = evidenceFingerprint,
            OpportunityId = opportunityId,
            Text = text,
        };

        return true;
    }

    private static Guid Identity(
        PiqAgentRole sender,
        PiqAgentRole recipient,
        Guid correlationId,
        AgentMessageKind kind,
        string input,
        string evidenceFingerprint) =>
        DeterministicGuid.Create(
            string.Create(
                CultureInfo.InvariantCulture,
                $"agent-message|{correlationId:N}|{sender}|{recipient}|{kind}|{evidenceFingerprint}|{input}"));

    private static void EnsureDistinctRoles(PiqAgentRole sender, PiqAgentRole recipient, Guid correlationId)
    {
        if (sender == recipient)
        {
            throw new ArgumentException(
                "An agent message needs two different roles: a role that queues work for itself feeds its own turn loop.",
                nameof(recipient));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException(
                "An agent message needs a correlation identifier, or its reply cannot be followed back to its request.",
                nameof(correlationId));
        }
    }
}
