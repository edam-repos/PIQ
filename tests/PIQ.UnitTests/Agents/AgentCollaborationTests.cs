using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Collaboration;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins <c>WI-0123</c>–<c>WI-0125</c> and <c>DEC-101</c>: consensus is evidence reconciliation over at most two rounds,
/// an ungrounded participant is challenged once and named in the dissent, a failed negotiation is still recorded, and a
/// cancelled one is not recorded as a result.
/// </summary>
public sealed class AgentCollaborationTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);

    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task TwoRolesThatAnswerAboutTheRecordedEvidenceReachConsensus()
    {
        var harness = CreateHarness();
        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            correlationId: Correlation);

        var outcome = await RunAsync(harness, request);

        Assert.Equal(AgentConsensusStatus.Consensus, outcome.Status);
        Assert.Equal(2, outcome.Participants.Count);
        Assert.All(outcome.Participants, participant => Assert.True(participant.IsGrounded));
        Assert.Empty(outcome.Dissent);
        Assert.Equal(1, outcome.Rounds);
        Assert.Equal(Correlation, outcome.CorrelationId);

        // The protocol is not a vote: each participant's prose is recorded, and the platform recorded no agreement out of
        // it beyond "everyone answered about the same evidence".
        Assert.All(outcome.Participants, participant => Assert.False(string.IsNullOrWhiteSpace(participant.Reply)));

        Assert.Single(harness.CollaborationAudit.Outcomes);
        Assert.Equal(2, harness.TurnAudit.Records.Count(record => record.CorrelationId == Correlation));
    }

    [Fact]
    public async Task AnUngroundedAnswerIsChallengedOnceAndRecoveryEndsInConsensus()
    {
        var harness = CreateHarness();
        var tampered = new HashSet<PiqAgentRole>();
        var coordinator = new AgentCollaborationCoordinator(
            new TamperingBus(harness.Bus, envelope => tampered.Add(envelope.Sender)),
            harness.Options,
            harness.CollaborationAudit);

        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            correlationId: Correlation);

        var outcome = await RunAsync(harness, request, coordinator);

        Assert.Equal(AgentConsensusStatus.Consensus, outcome.Status);
        Assert.Equal(2, outcome.Rounds);
        Assert.All(outcome.Participants, participant => Assert.Equal(2, participant.Rounds));
        Assert.All(outcome.Participants, participant => Assert.True(participant.IsGrounded));
        Assert.Empty(outcome.Dissent);
    }

    [Theory]
    [InlineData(1, AgentConsensusStatus.QuorumOnly)]
    [InlineData(2, AgentConsensusStatus.NoQuorum)]
    public async Task AnAnswerThatNeverGroundsDecidesTheOutcomeByTheQuorum(
        int quorum,
        AgentConsensusStatus expected)
    {
        var harness = CreateHarness();
        var coordinator = new AgentCollaborationCoordinator(
            new TamperingBus(harness.Bus, envelope => envelope.Sender == PiqAgentRole.RiskAnalyst),
            harness.Options,
            harness.CollaborationAudit);

        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            minimumParticipants: quorum,
            correlationId: Correlation);

        var outcome = await RunAsync(harness, request, coordinator);

        Assert.Equal(expected, outcome.Status);
        Assert.Equal(2, outcome.Rounds);
        Assert.Equal(new[] { PiqAgentRole.RiskAnalyst }, outcome.Dissent);
        Assert.Single(outcome.Participants, participant => participant.IsGrounded);
        Assert.Single(harness.CollaborationAudit.Outcomes);
    }

    [Fact]
    public async Task ACancelledNegotiationIsNotRecordedAsAnOutcome()
    {
        var harness = CreateHarness();
        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence");

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => harness.Coordinator.NegotiateAsync(request, cancellation.Token));

        Assert.Empty(harness.CollaborationAudit.Outcomes);
        Assert.Empty(harness.TurnAudit.Records);
    }

    [Fact]
    public void TheOutcomeFingerprintIsContentDerivedAndNeverTheClock()
    {
        var participant = new AgentCollaborationParticipant
        {
            Role = PiqAgentRole.ThesisGuardian,
            Rounds = 1,
            IsGrounded = true,
            EvidenceFingerprint = "evidence",
            ResponseFingerprint = "response-a",
            Reply = "an explanation",
        };

        var first = new AgentCollaborationOutcome
        {
            CorrelationId = Correlation,
            Status = AgentConsensusStatus.Consensus,
            EvidenceFingerprint = "evidence",
            Rounds = 1,
            Participants = [participant],
            Dissent = [],
        };

        var same = first with { Participants = new[] { participant } };
        var changed = first with
        {
            Participants = [participant with { ResponseFingerprint = "response-b" }],
        };

        Assert.Equal(first.Fingerprint, same.Fingerprint);
        Assert.NotEqual(first.Fingerprint, changed.Fingerprint);    }

    [Fact]
    public void TheParticipantsAreSortedSoTheSameSetIsTheSameNegotiation()
    {
        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.RiskAnalyst, PiqAgentRole.ThesisGuardian],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            correlationId: Correlation);

        Assert.Equal(new[] { PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst }, request.Participants);
        Assert.Contains("drawdown-evidence", request.OpeningInput(), StringComparison.Ordinal);
        Assert.Contains("Reconcile", request.ChallengeInput(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ANegotiationNeedsTwoParticipantsAndNeitherMayBeTheInitiator(int caseIndex)
    {
        var participants = caseIndex == 0
            ? new[] { PiqAgentRole.ThesisGuardian }
            : [PiqAgentRole.OpportunityAnalyst, PiqAgentRole.ThesisGuardian];

        Assert.Throws<ArgumentException>(() => AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            participants,
            "Explain the recorded drawdown.",
            "drawdown-evidence"));
    }

    [Fact]
    public void ARepeatedParticipantIsRefused()
    {
        var exception = Assert.Throws<ArgumentException>(() => AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst, PiqAgentRole.ThesisGuardian],
            "Explain the recorded drawdown.",
            "drawdown-evidence"));

        Assert.Contains("repeats a role", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AQuestionWithoutRecordedEvidenceIsRefused()
    {
        Assert.Throws<ArgumentException>(() => AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            " "));
    }

    [Fact]
    public void TheProtocolRunsAtMostTwoRoundsAndTheQuorumCannotExceedTheParticipants()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            maximumRounds: 3));

        Assert.Throws<ArgumentOutOfRangeException>(() => AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown.",
            "drawdown-evidence",
            minimumParticipants: 3));
    }

    private static async Task<AgentCollaborationOutcome> RunAsync(
        Harness harness,
        AgentCollaborationRequest request,
        AgentCollaborationCoordinator? coordinator = null)
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var pumps = Drive(harness.Pump, request.Participants, cancellation.Token);

        try
        {
            return await (coordinator ?? harness.Coordinator).NegotiateAsync(request, cancellation.Token);
        }
        finally
        {
            await cancellation.CancelAsync();

            try
            {
                await Task.WhenAll(pumps);
            }
            catch (OperationCanceledException)
            {
                // The pumps are cancelled by design once the negotiation has a result.
            }
        }
    }

    private static Task[] Drive(AgentBusTurnPump pump, IReadOnlyList<PiqAgentRole> roles, CancellationToken cancellationToken) =>
        roles
            .Select(role => Task.Run(async () =>
            {
                try
                {
                    await foreach (var _ in pump.RunAsync(role, cancellationToken))
                    {
                    }
                }
                catch (OperationCanceledException)
                {
                    // The negotiation is over; a pump has nothing left to drive.
                }
            }))
            .ToArray();

    private static Harness CreateHarness()
    {
        var options = new AgentOptions
        {
            Enabled = true,
            ChannelCapacity = 16,
            CollaborationTimeoutSeconds = 5,
        };

        var bus = new InProcessAgentMessageBus(new AgentChannelRouter(16), new AgentMessageLedger(64));
        var turnAudit = new InMemoryAgentTurnAuditSink();
        var executor = new AgentTurnExecutor(
            new RecordingAgentModelClient((request, _) => ValueTask.FromResult(new AgentModelResponse
            {
                // The answer depends on the ask, as a real answer does. A constant answer would make round two's reply
                // identical to round one's, which the content-derived identity is entitled to treat as the same message.
                Text = $"test answer for {request.Role} over {request.Fingerprint[..12]}",
                ModelId = RecordingAgentModelClient.ModelIdentifier,
            })),
            turnAudit,
            options,
            AgentRoleCatalog.Default,
            new FixedTimeProvider(Now));

        var collaborationAudit = new InMemoryAgentCollaborationAuditSink();

        return new Harness(
            bus,
            new AgentBusTurnPump(bus, executor),
            turnAudit,
            collaborationAudit,
            options,
            new AgentCollaborationCoordinator(bus, options, collaborationAudit));
    }

    private sealed record Harness(
        IAgentMessageBus Bus,
        AgentBusTurnPump Pump,
        InMemoryAgentTurnAuditSink TurnAudit,
        InMemoryAgentCollaborationAuditSink CollaborationAudit,
        AgentOptions Options,
        AgentCollaborationCoordinator Coordinator);

    /// <summary>A bus double that changes an answer's evidence fingerprint, so the coordinator sees an ungrounded reply.</summary>
    private sealed class TamperingBus : IAgentMessageBus
    {
        private readonly IAgentMessageBus _inner;
        private readonly Func<AgentMessageEnvelope, bool> _tamper;

        public TamperingBus(IAgentMessageBus inner, Func<AgentMessageEnvelope, bool> tamper)
        {
            _inner = inner;
            _tamper = tamper;
        }

        public string TransportName => _inner.TransportName;

        public bool IsStarted => _inner.IsStarted;

        public string UnavailableReason => _inner.UnavailableReason;

        public ValueTask PublishAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default) =>
            _inner.PublishAsync(envelope, cancellationToken);

        public async IAsyncEnumerable<AgentMessageEnvelope> SubscribeAsync(
            PiqAgentRole role,
            AgentMessageKind kind,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var envelope in _inner
                               .SubscribeAsync(role, kind, cancellationToken)
                               .WithCancellation(cancellationToken))
            {
                yield return envelope.Kind == AgentMessageKind.Response && _tamper(envelope)
                    ? Retarget(envelope)
                    : envelope;
            }
        }

        /// <summary>
        /// Rebuilds the answer as if the participant had explained a different recorded fact. The identity is recomputed
        /// from the new content, so what the coordinator sees is a well-formed reply attached to the wrong evidence — not
        /// a tampered envelope that no transport could produce.
        /// </summary>
        private static AgentMessageEnvelope Retarget(AgentMessageEnvelope reply)
        {
            var request = AgentMessageEnvelope.Request(
                reply.Recipient,
                reply.Sender,
                reply.CorrelationId,
                reply.Input,
                "tampered-evidence",
                reply.OpportunityId);

            return AgentMessageEnvelope.Reply(
                request,
                new AgentModelResponse
                {
                    Text = reply.Text ?? "(no explanation)",
                    ModelId = "tampered-test-double",
                });
        }
    }
}
