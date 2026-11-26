using System.Globalization;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Collaboration;

/// <summary>How one negotiation ended (<c>WI-0124</c>, <c>DEC-101</c>).</summary>
public enum AgentConsensusStatus
{
    /// <summary>Every participant answered about the recorded evidence.</summary>
    Consensus = 0,

    /// <summary>At least the quorum answered about the recorded evidence, but not every participant.</summary>
    QuorumOnly = 1,

    /// <summary>Fewer participants than the quorum answered about the recorded evidence.</summary>
    NoQuorum = 2,
}

/// <summary>
/// One participant's contribution to a negotiation (<c>WI-0123</c>): how many rounds it took, whether it answered about
/// the recorded evidence, and the explanation it gave.
/// </summary>
/// <remarks>
/// <see cref="Reply"/> is recorded as the agent's prose. Nothing in the platform parses it: a stance or a number read
/// out of a sentence would be a conclusion no recorded fact supports (<c>DEC-101</c>).
/// </remarks>
public sealed record AgentCollaborationParticipant
{
    /// <summary>Role consulted.</summary>
    public required PiqAgentRole Role { get; init; }

    /// <summary>How many request rounds this participant was sent; zero when no round reached it.</summary>
    public required int Rounds { get; init; }

    /// <summary>Whether the participant answered about the requested recorded evidence.</summary>
    public required bool IsGrounded { get; init; }

    /// <summary>Evidence fingerprint the participant's answer carried; empty when it did not answer.</summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Digest of the whole reply envelope; empty when the participant did not answer.</summary>
    public string ResponseFingerprint { get; init; } = string.Empty;

    /// <summary>The explanation the participant gave, as written; empty when it did not answer.</summary>
    public string Reply { get; init; } = string.Empty;
}

/// <summary>
/// The recorded result of one negotiation (<c>WI-0123</c>, <c>WI-0125</c>): the status, the rounds, one entry per
/// participant, the dissent and a content-derived fingerprint with no clock in it.
/// </summary>
/// <remarks>
/// The outcome is recorded even when it is <see cref="AgentConsensusStatus.NoQuorum"/>: a failed negotiation is a fact
/// the platform must be able to show. The fingerprint covers the status, the evidence and every participant's answer, so
/// two negotiations over the same facts are the same outcome and a changed answer is a different one (<c>DEC-039</c>).
/// </remarks>
public sealed record AgentCollaborationOutcome
{
    /// <summary>Conversation the negotiation ran under; the same correlation every turn audit row carries.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>How the negotiation ended.</summary>
    public required AgentConsensusStatus Status { get; init; }

    /// <summary>Fingerprint of the recorded evidence the negotiation reconciled.</summary>
    public required string EvidenceFingerprint { get; init; }

    /// <summary>How many rounds the protocol actually ran.</summary>
    public required int Rounds { get; init; }

    /// <summary>One entry per consulted role, in the request's sorted order.</summary>
    public required IReadOnlyList<AgentCollaborationParticipant> Participants { get; init; }

    /// <summary>Roles that never answered about the recorded evidence.</summary>
    public required IReadOnlyList<PiqAgentRole> Dissent { get; init; }

    /// <summary>Digest of the whole outcome, content and status, never the clock.</summary>
    public string Fingerprint =>
        AgentFingerprint.Digest(
            string.Create(
                CultureInfo.InvariantCulture,
                $"agent-collaboration|{CorrelationId:N}|{Status}|{EvidenceFingerprint}|{Rounds}|{Participants.Count}|{string.Join(';', Participants.Select(Describe))}"));

    private static string Describe(AgentCollaborationParticipant participant) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{participant.Role}:{participant.Rounds}:{participant.IsGrounded}:{participant.EvidenceFingerprint}:{participant.ResponseFingerprint}");
}
