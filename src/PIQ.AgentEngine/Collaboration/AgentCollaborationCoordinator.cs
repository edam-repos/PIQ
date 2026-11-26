using System.Globalization;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Collaboration;

/// <summary>
/// Runs a cross-agent negotiation over the message bus (<c>WI-0124</c>, <c>DEC-101</c>): it publishes the question to
/// every participant, collects the answers addressed to the initiator, challenges the roles whose answer was not
/// attached to the recorded evidence, and records the outcome.
/// </summary>
/// <remarks>
/// <para>
/// <b>Consensus is evidence reconciliation, not a vote.</b> A participant is grounded when its reply is attached to the
/// requested recorded evidence and carries an explanation. The coordinator never reads a stance or a number out of the
/// prose: a conclusion parsed from a sentence would be a fact the platform did not record. What it can verify — that
/// every consulted role answered about the same fact — is what it records.
/// </para>
/// <para>
/// <b>Two rounds at most.</b> Round one opens; round two challenges only the ungrounded participants, naming the
/// recorded evidence. A role that still does not ground is named in <see cref="AgentCollaborationOutcome.Dissent"/>.
/// </para>
/// <para>
/// <b>Who runs the turns.</b> This coordinator only publishes and collects. A participant answers because something is
/// driving its inbox — <see cref="AgentBusTurnPump"/>, in a test or in a deployment. That separation is what keeps the
/// coordinator free of a model client and a tool surface.
/// </para>
/// <para>
/// <b>One reader per reply queue.</b> While a negotiation runs, the coordinator is the reader of the initiator's replies
/// queue; a reply for another correlation is ignored. That is the price of a correlation-addressed queue without a
/// broker-side selector, and it is recorded here rather than hidden.
/// </para>
/// </remarks>
public sealed class AgentCollaborationCoordinator
{
    private readonly IAgentMessageBus _bus;
    private readonly AgentOptions _options;
    private readonly IAgentCollaborationAuditSink _auditSink;

    /// <summary>Creates the coordinator.</summary>
    /// <param name="bus">Transport every request and reply crosses.</param>
    /// <param name="options">Round timeout and channel bounds.</param>
    /// <param name="auditSink">Where the outcome is recorded.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public AgentCollaborationCoordinator(
        IAgentMessageBus bus,
        AgentOptions options,
        IAgentCollaborationAuditSink auditSink)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(auditSink);

        _bus = bus;
        _options = options;
        _auditSink = auditSink;
    }

    /// <summary>Runs the negotiation and records its outcome, whatever the status.</summary>
    /// <param name="request">Validated negotiation request.</param>
    /// <param name="cancellationToken">Cancellation token; a cancelled negotiation is not recorded as a consensus.</param>
    /// <returns>The recorded outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled the negotiation.</exception>
    public async Task<AgentCollaborationOutcome> NegotiateAsync(
        AgentCollaborationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var replies = new Dictionary<PiqAgentRole, AgentMessageEnvelope>();
        var rounds = new Dictionary<PiqAgentRole, int>();
        var pending = request.Participants.ToArray();
        var roundsRun = 0;

        for (var round = 1; round <= request.MaximumRounds && pending.Length > 0; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            roundsRun = round;

            foreach (var role in pending)
            {
                rounds[role] = round;
            }

            var found = await ExchangeAsync(request, pending, round, cancellationToken).ConfigureAwait(false);

            // A caller that cancelled while a round was in flight must not have its cancellation recorded as a
            // negotiation result: a cancelled negotiation is not a consensus (WI-0125).
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var (role, reply) in found)
            {
                replies[role] = reply;
            }

            pending = pending
                .Where(role => !IsGrounded(replies.GetValueOrDefault(role), role, request))
                .ToArray();
        }

        var participants = request.Participants
            .Select(role => Describe(role, replies, rounds, request))
            .ToArray();

        var groundedCount = participants.Count(participant => participant.IsGrounded);

        var status = groundedCount == participants.Length
            ? AgentConsensusStatus.Consensus
            : groundedCount >= request.MinimumParticipants
                ? AgentConsensusStatus.QuorumOnly
                : AgentConsensusStatus.NoQuorum;

        var outcome = new AgentCollaborationOutcome
        {
            CorrelationId = request.CorrelationId,
            Status = status,
            EvidenceFingerprint = request.EvidenceFingerprint,
            Rounds = roundsRun,
            Participants = participants,
            Dissent = participants
                .Where(participant => !participant.IsGrounded)
                .Select(participant => participant.Role)
                .ToArray(),
        };

        await _auditSink.RecordAsync(outcome, CancellationToken.None).ConfigureAwait(false);

        return outcome;
    }

    private async Task<Dictionary<PiqAgentRole, AgentMessageEnvelope>> ExchangeAsync(
        AgentCollaborationRequest request,
        IReadOnlyList<PiqAgentRole> participants,
        int round,
        CancellationToken cancellationToken)
    {
        var found = new Dictionary<PiqAgentRole, AgentMessageEnvelope>();
        var wanted = participants.ToHashSet();

        using var roundToken = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        if (_options.CollaborationTimeoutSeconds > 0)
        {
            roundToken.CancelAfter(TimeSpan.FromSeconds(_options.CollaborationTimeoutSeconds));
        }

        var collecting = CollectAsync(request, wanted, found, roundToken.Token);

        try
        {
            foreach (var role in participants)
            {
                var input = round == 1 ? request.OpeningInput() : request.ChallengeInput();

                var envelope = AgentMessageEnvelope.Request(
                    request.Initiator,
                    role,
                    request.CorrelationId,
                    input,
                    request.EvidenceFingerprint,
                    request.OpportunityId);

                await _bus.PublishAsync(envelope, roundToken.Token).ConfigureAwait(false);
            }

            await collecting.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The round's own bound elapsed. Whatever arrived is this round's result, and the protocol decides
            // grounding from it: a silent participant is ungrounded, not a reason to fail the negotiation. The
            // collector is awaited so no subscription outlives the round.
            try
            {
                await collecting.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The collector observes the same round bound; its cancellation is the end of the round.
            }
        }
        catch
        {
            // The caller gave up, or the transport failed. Let the collector finish before the exception leaves, so a
            // subscription is not left running behind a failed negotiation.
            await roundToken.CancelAsync().ConfigureAwait(false);

            try
            {
                await collecting.ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The collector's own cancellation is expected here; the caller's exception is the one that matters.
            }

            throw;
        }

        return found;
    }

    private async Task CollectAsync(
        AgentCollaborationRequest request,
        HashSet<PiqAgentRole> wanted,
        Dictionary<PiqAgentRole, AgentMessageEnvelope> found,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var reply in _bus
                               .SubscribeAsync(request.Initiator, AgentMessageKind.Response, cancellationToken)
                               .ConfigureAwait(false))
            {
                if (reply.CorrelationId != request.CorrelationId ||
                    reply.Recipient != request.Initiator ||
                    !wanted.Contains(reply.Sender) ||
                    found.ContainsKey(reply.Sender))
                {
                    continue;
                }

                found[reply.Sender] = reply;

                if (found.Count == wanted.Count)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The round's bound elapsed with answers outstanding; the collected set is the round's result.
        }
    }

    private static AgentCollaborationParticipant Describe(
        PiqAgentRole role,
        Dictionary<PiqAgentRole, AgentMessageEnvelope> replies,
        Dictionary<PiqAgentRole, int> rounds,
        AgentCollaborationRequest request)
    {
        replies.TryGetValue(role, out var reply);

        return new AgentCollaborationParticipant
        {
            Role = role,
            Rounds = rounds.GetValueOrDefault(role),
            IsGrounded = IsGrounded(reply, role, request),
            EvidenceFingerprint = reply?.EvidenceFingerprint ?? string.Empty,
            ResponseFingerprint = reply?.Fingerprint ?? string.Empty,
            Reply = reply?.Text ?? string.Empty,
        };
    }

    private static bool IsGrounded(
        AgentMessageEnvelope? reply,
        PiqAgentRole role,
        AgentCollaborationRequest request) =>
        reply is not null &&
        reply.Kind == AgentMessageKind.Response &&
        reply.Sender == role &&
        reply.Recipient == request.Initiator &&
        reply.CorrelationId == request.CorrelationId &&
        string.Equals(reply.EvidenceFingerprint, request.EvidenceFingerprint, StringComparison.Ordinal) &&
        !string.IsNullOrWhiteSpace(reply.Text);

    /// <summary>
    /// The one line the coordinator can say about a negotiation without reading prose: how many participants answered
    /// about the recorded evidence.
    /// </summary>
    /// <param name="outcome">Outcome to describe.</param>
    /// <returns>A sentence naming the status, the grounded count and the dissent.</returns>
    public static string Describe(AgentCollaborationOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        var grounded = outcome.Participants.Count(participant => participant.IsGrounded);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{outcome.Status}: {grounded}/{outcome.Participants.Count} participant(s) answered about the recorded evidence in {outcome.Rounds} round(s); dissent: {(outcome.Dissent.Count == 0 ? "none" : string.Join(", ", outcome.Dissent))}.");
    }
}
