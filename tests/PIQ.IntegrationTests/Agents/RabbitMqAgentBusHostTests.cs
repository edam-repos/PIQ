using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Collaboration;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;
using PIQ.Messaging.RabbitMq;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Proves <c>WI-0119</c>, <c>WI-0120</c> and <c>WI-0126</c> against the compose RabbitMQ: a request crosses the broker and
/// comes back as a recorded turn, a redelivery is admitted once, a two-role negotiation reaches consensus, and the
/// guardrail and audit row are the same ones the in-process path uses.
/// </summary>
[Trait("Category", "Integration")]
public sealed class RabbitMqAgentBusHostTests : IClassFixture<RabbitMqAgentBusFactory>
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(25);

    private readonly RabbitMqAgentBusFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host configured for the RabbitMQ transport.</param>
    public RabbitMqAgentBusHostTests(RabbitMqAgentBusFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARequestCrossesTheBrokerAndComesBackAsARecordedTurn()
    {
        RequireBrokerPassword();

        var bus = _factory.Services.GetRequiredService<IAgentMessageBus>();
        var executor = _factory.Services.GetRequiredService<AgentTurnExecutor>();
        var turns = _factory.Services.GetRequiredService<IAgentTurnReader>();
        var correlation = Guid.NewGuid();
        var evidence = $"broker-round-trip-{correlation:N}";

        Assert.Equal(MassTransitAgentMessageBus.Identifier, bus.TransportName);

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.OpportunityAnalyst,
            PiqAgentRole.ThesisGuardian,
            correlation,
            "Explain the recorded thesis and name no number the platform did not record.",
            evidence);

        await BrokerAsync(() => bus.PublishAsync(request).AsTask());

        var delivered = await BrokerAsync(() => ReadOneAsync(
            bus,
            request.Recipient,
            AgentMessageKind.Request,
            envelope => envelope.MessageId == request.MessageId));

        Assert.NotNull(delivered);
        Assert.Equal(request.MessageId, delivered!.MessageId);
        Assert.Equal(request.Fingerprint, delivered.Fingerprint);

        var turn = await BrokerAsync(() => executor.ExecuteAsync(delivered));

        Assert.True(turn.Record.IsCompleted);
        Assert.NotNull(turn.Response);

        await BrokerAsync(() => bus.PublishAsync(turn.Response!).AsTask());

        var reply = await BrokerAsync(() => ReadOneAsync(
            bus,
            request.Sender,
            AgentMessageKind.Response,
            envelope => envelope.CorrelationId == correlation));

        Assert.NotNull(reply);
        Assert.Equal(correlation, reply!.CorrelationId);
        Assert.Equal(evidence, reply.EvidenceFingerprint);
        Assert.Equal(turn.Response!.Text, reply.Text);
        Assert.Equal(turn.Response.Fingerprint, reply.Fingerprint);

        var recorded = await turns.ReadRecentAsync(50);

        Assert.Contains(
            recorded,
            record => record.CorrelationId == correlation &&
                      record.Role == PiqAgentRole.ThesisGuardian &&
                      record.Sender == PiqAgentRole.OpportunityAnalyst &&
                      record.IsCompleted);

        // The bus path reaches the same tool surface as every other path: a write-shaped tool is refused, and the only
        // tools in the box are the five read tools (DEC-099).
        using var scope = _factory.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<GuardrailedAgentToolRunner>();
        var toolbox = scope.ServiceProvider.GetRequiredService<IAgentToolbox>();

        Assert.Equal(
            AgentToolNames.All.OrderBy(name => name, StringComparer.OrdinalIgnoreCase),
            toolbox.ToolNames.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));

        var refusal = await runner.ReadAsync(new AgentToolCall
        {
            ToolName = "Analytics.Execute",
            RequestedBy = PiqAgentRole.ThesisGuardian,
            CorrelationId = correlation,
        });

        Assert.True(refusal.IsRefused);
        Assert.Contains("Analytics determine facts", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheSameEnvelopeDeliveredTwiceIsAdmittedOnceOverTheBroker()
    {
        RequireBrokerPassword();

        var bus = _factory.Services.GetRequiredService<IAgentMessageBus>();
        var correlation = Guid.NewGuid();

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.NewsAnalyst,
            correlation,
            "Has this story appeared in the recorded memory before?",
            $"broker-duplicate-{correlation:N}");

        await BrokerAsync(() => bus.PublishAsync(request).AsTask());
        await BrokerAsync(() => bus.PublishAsync(request).AsTask());

        var first = await BrokerAsync(() => ReadOneAsync(
            bus,
            request.Recipient,
            AgentMessageKind.Request,
            envelope => envelope.MessageId == request.MessageId));

        Assert.NotNull(first);
        Assert.Equal(request.MessageId, first!.MessageId);

        var second = await ReadOneAsync(
            bus,
            request.Recipient,
            AgentMessageKind.Request,
            envelope => envelope.MessageId == request.MessageId,
            TimeSpan.FromSeconds(3));

        Assert.Null(second);
    }

    [Fact]
    public async Task ATwoRoleNegotiationReachesConsensusOverTheBroker()
    {
        RequireBrokerPassword();

        var coordinator = _factory.Services.GetRequiredService<AgentCollaborationCoordinator>();
        var pump = _factory.Services.GetRequiredService<AgentBusTurnPump>();
        var outcomeSink = (InMemoryAgentCollaborationAuditSink)_factory.Services
            .GetRequiredService<IAgentCollaborationAuditSink>();
        var turnAudit = _factory.Services.GetRequiredService<IAgentTurnReader>();

        var correlation = Guid.NewGuid();

        var request = AgentCollaborationRequest.Create(
            PiqAgentRole.OpportunityAnalyst,
            [PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst],
            "Explain the recorded drawdown from the recorded assessment.",
            $"broker-negotiation-{correlation:N}",
            correlationId: correlation);

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var pumps = DriveAsync(pump, request.Participants, cancellation.Token);

        AgentCollaborationOutcome outcome;

        try
        {
            outcome = await BrokerAsync(() => coordinator.NegotiateAsync(request, cancellation.Token));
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
                // The pumps are cancelled once the negotiation has a result.
            }
        }

        Assert.Equal(AgentConsensusStatus.Consensus, outcome.Status);
        Assert.Equal(2, outcome.Participants.Count);
        Assert.All(outcome.Participants, participant => Assert.True(participant.IsGrounded));
        Assert.Empty(outcome.Dissent);
        Assert.Contains(
            outcomeSink.Outcomes,
            recorded => recorded.CorrelationId == correlation && recorded.Status == AgentConsensusStatus.Consensus);

        var recorded = await turnAudit.ReadRecentAsync(50);
        var turns = recorded
            .Where(record => record.CorrelationId == correlation && record.IsCompleted)
            .ToArray();

        Assert.Equal(2, turns.Length);
        Assert.Equal(
            request.Participants.OrderBy(role => role),
            turns.Select(record => record.Role).OrderBy(role => role));
    }

    [Fact]
    public async Task ABusWithoutABrokerSaysWhatToRunRatherThanPassingSilently()
    {
        var bus = new MassTransitAgentMessageBus(
            new RabbitMqBusOptions
            {
                Host = "localhost",
                Port = 5679,
                Password = "not-the-brokers",
                ConnectionTimeoutSeconds = 1,
            },
            new AgentBusOptions { QueuePrefix = $"piq.agent.absent.{Guid.NewGuid():N}" },
            new AgentOptions { ChannelCapacity = 4 },
            new AgentMessageLedger(8),
            NullLogger<MassTransitAgentMessageBus>.Instance);

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.OpportunityAnalyst,
            PiqAgentRole.ThesisGuardian,
            Guid.NewGuid(),
            "Explain the recorded thesis.",
            "absent-broker-evidence");

        try
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await bus.PublishAsync(request).ConfigureAwait(false));

            Assert.Contains("docker compose up -d", exception.Message, StringComparison.Ordinal);
            Assert.Contains("RABBITMQ_DEFAULT_*", exception.Message, StringComparison.Ordinal);
            Assert.False(bus.IsStarted);
            Assert.False(string.IsNullOrWhiteSpace(bus.UnavailableReason));
        }
        finally
        {
            await bus.DisposeAsync();
        }
    }

    private void RequireBrokerPassword()
    {
        if (string.IsNullOrWhiteSpace(RabbitMqAgentBusFactory.BrokerPassword))
        {
            Assert.Fail(
                "The integration suite needs the compose broker's credentials. Copy .env.example to .env, set " +
                "RABBITMQ_DEFAULT_PASS, and run 'docker compose up -d' (RabbitMQ on localhost:5672).");
        }
    }

    private static async Task<T> BrokerAsync<T>(Func<Task<T>> body)
    {
        try
        {
            return await body();
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("RabbitMQ", StringComparison.Ordinal))
        {
            Assert.Fail(
                "The RabbitMQ broker is not reachable. Run 'docker compose up -d' and check RABBITMQ_DEFAULT_* in .env. " +
                $"Underlying error: {exception.Message}");

            return default!;
        }
    }

    private static async Task BrokerAsync(Func<Task> body)
    {
        try
        {
            await body();
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("RabbitMQ", StringComparison.Ordinal))
        {
            Assert.Fail(
                "The RabbitMQ broker is not reachable. Run 'docker compose up -d' and check RABBITMQ_DEFAULT_* in .env. " +
                $"Underlying error: {exception.Message}");
        }
    }

    private static async Task<AgentMessageEnvelope?> ReadOneAsync(
        IAgentMessageBus bus,
        PiqAgentRole role,
        AgentMessageKind kind,
        Func<AgentMessageEnvelope, bool>? match = null,
        TimeSpan? timeout = null)
    {
        using var cancellation = new CancellationTokenSource(timeout ?? ReadTimeout);

        try
        {
            await foreach (var envelope in bus.SubscribeAsync(role, kind, cancellation.Token))
            {
                if (match is null || match(envelope))
                {
                    return envelope;
                }
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }

        return null;
    }

    private static Task[] DriveAsync(
        AgentBusTurnPump pump,
        IReadOnlyList<PiqAgentRole> roles,
        CancellationToken cancellationToken) =>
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
}

