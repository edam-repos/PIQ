using System.Globalization;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Collaboration;

/// <summary>
/// One cross-agent negotiation (<c>WI-0123</c>): a question about one recorded fact, put to at least two roles, with a
/// quorum and a bounded number of rounds.
/// </summary>
/// <remarks>
/// <para>
/// The request names the recorded evidence fingerprint it is about. That is not decoration: the protocol reconciles
/// whether every participant's explanation was attached to the same recorded fact, and an explanation that is attached
/// to nothing cannot be reconciled (<c>DEC-101</c>).
/// </para>
/// <para>
/// The participants are sorted by role, so two requests that name the same set produce the same participant order and
/// therefore the same outcome fingerprint, whatever order the caller listed them in.
/// </para>
/// <para>
/// There is no field for a score, a stance, a target or an order. The platform cannot ask a model for a conclusion it
/// would then treat as a fact; the prose each role returns is recorded as its explanation and never parsed.
/// </para>
/// </remarks>
public sealed record AgentCollaborationRequest
{
    /// <summary>Conversation every request and reply carries, and every turn audit row records.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>Role that raises the requests and collects the answers.</summary>
    public required PiqAgentRole Initiator { get; init; }

    /// <summary>Roles being consulted; at least two, none of them the initiator, sorted by role.</summary>
    public required IReadOnlyList<PiqAgentRole> Participants { get; init; }

    /// <summary>The question every participant is asked.</summary>
    public required string Question { get; init; }

    /// <summary>Fingerprint of the recorded fact the negotiation is about.</summary>
    public required string EvidenceFingerprint { get; init; }

    /// <summary>Opportunity the negotiation is about, when it is about one.</summary>
    public Guid? OpportunityId { get; init; }

    /// <summary>How many grounded participants make the outcome a quorum rather than no quorum.</summary>
    public int MinimumParticipants { get; init; } = 1;

    /// <summary>How many rounds the protocol may run; the evidence reconciliation needs at most two.</summary>
    public int MaximumRounds { get; init; } = 2;

    /// <summary>Creates and validates a negotiation request.</summary>
    /// <param name="initiator">Role that raises the requests.</param>
    /// <param name="participants">Roles to consult; at least two and none equal to the initiator.</param>
    /// <param name="question">Question every participant is asked.</param>
    /// <param name="evidenceFingerprint">Fingerprint of the recorded fact under discussion.</param>
    /// <param name="opportunityId">Opportunity the negotiation is about, when it is about one.</param>
    /// <param name="minimumParticipants">Quorum; between one and the participant count.</param>
    /// <param name="maximumRounds">One or two rounds.</param>
    /// <param name="correlationId">Conversation identifier; a new one is generated when absent.</param>
    /// <returns>The validated request, with participants sorted by role.</returns>
    /// <exception cref="ArgumentException">
    /// A role is undefined, the participant list is too short, repeats a role or names the initiator, the question or the
    /// evidence fingerprint is blank, or the quorum or the round bound is out of range.
    /// </exception>
    public static AgentCollaborationRequest Create(
        PiqAgentRole initiator,
        IEnumerable<PiqAgentRole> participants,
        string question,
        string evidenceFingerprint,
        Guid? opportunityId = null,
        int minimumParticipants = 1,
        int maximumRounds = 2,
        Guid? correlationId = null)
    {
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        ArgumentException.ThrowIfNullOrWhiteSpace(evidenceFingerprint);

        if (!Enum.IsDefined(initiator))
        {
            throw new ArgumentException("The initiator is not an agent role the platform defines.", nameof(initiator));
        }

        var supplied = participants.ToArray();
        var ordered = supplied.Distinct().OrderBy(role => role).ToArray();

        if (ordered.Length < 2)
        {
            throw new ArgumentException(
                "A negotiation needs at least two different participants; one role answering itself is not a collaboration.",
                nameof(participants));
        }

        if (ordered.Any(role => !Enum.IsDefined(role)))
        {
            throw new ArgumentException(
                "A participant is not an agent role the platform defines.",
                nameof(participants));
        }

        if (ordered.Contains(initiator))
        {
            throw new ArgumentException(
                "The initiator cannot be one of its own participants; a role that asks itself feeds its own turn loop.",
                nameof(participants));
        }

        if (ordered.Length != supplied.Length)
        {
            throw new ArgumentException(
                "The participant list repeats a role; a role is consulted once per negotiation.",
                nameof(participants));
        }

        if (minimumParticipants < 1 || minimumParticipants > ordered.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumParticipants),
                minimumParticipants,
                "The quorum must be between one and the number of participants.");
        }

        if (maximumRounds is < 1 or > 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumRounds),
                maximumRounds,
                "The evidence reconciliation runs in at most two rounds; a third would be a different protocol.");
        }

        var correlation = correlationId ?? Guid.NewGuid();

        if (correlation == Guid.Empty)
        {
            throw new ArgumentException(
                "A negotiation needs a correlation identifier, or its replies cannot be collected.",
                nameof(correlationId));
        }

        return new AgentCollaborationRequest
        {
            CorrelationId = correlation,
            Initiator = initiator,
            Participants = ordered,
            Question = question,
            EvidenceFingerprint = evidenceFingerprint,
            OpportunityId = opportunityId,
            MinimumParticipants = minimumParticipants,
            MaximumRounds = maximumRounds,
        };
    }

    /// <summary>The request text a participant receives in the first round.</summary>
    /// <returns>The question plus the recorded evidence the answer must be attached to.</returns>
    public string OpeningInput() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{Question} Answer about the recorded evidence {EvidenceFingerprint} and state no number the platform did not record.");

    /// <summary>The request text a participant receives when its first answer was not grounded.</summary>
    /// <returns>The challenge, naming the evidence the other participants were attached to.</returns>
    public string ChallengeInput() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{Question} Your previous answer was not attached to the recorded evidence {EvidenceFingerprint}. Reconcile your explanation with that evidence; do not change the recorded number.");
}
