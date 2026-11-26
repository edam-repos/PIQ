using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins <c>WI-0122</c>: the bus turn pump is the loop a hosted service will drive (<c>WI-0092</c> stays separate), it
/// crosses the same executor and audit row as the in-process dispatcher, and it publishes the answer back to the sender.
/// </summary>
public sealed class AgentBusTurnPumpTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task OneBusDeliveredRequestProducesOneAuditRowAndOneReply()
    {
        var ledger = new AgentMessageLedger(16);
        var bus = new InProcessAgentMessageBus(new AgentChannelRouter(8), ledger);
        var audit = new InMemoryAgentTurnAuditSink();
        var options = new AgentOptions { Enabled = true, ChannelCapacity = 8, CollaborationTimeoutSeconds = 5 };
        var executor = new AgentTurnExecutor(
            new RecordingAgentModelClient(),
            audit,
            options,
            AgentRoleCatalog.Default,
            new FixedTimeProvider(Now));

        var pump = new AgentBusTurnPump(bus, executor);
        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.OpportunityAnalyst,
            PiqAgentRole.ThesisGuardian,
            Guid.NewGuid(),
            "Explain the recorded thesis.",
            "thesis-fingerprint");

        await bus.PublishAsync(request);

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        AgentTurnResult? turn = null;

        await foreach (var result in pump.RunAsync(PiqAgentRole.ThesisGuardian, cancellation.Token))
        {
            turn = result;
            break;
        }

        Assert.NotNull(turn);
        Assert.True(turn!.Record.IsCompleted);
        Assert.Equal(PiqAgentRole.ThesisGuardian, turn.Record.Role);
        Assert.Equal(PiqAgentRole.OpportunityAnalyst, turn.Record.Sender);
        Assert.Equal(request.CorrelationId, turn.Record.CorrelationId);
        Assert.Single(audit.Records);

        var reply = await ReadOneAsync(bus, PiqAgentRole.OpportunityAnalyst, AgentMessageKind.Response, cancellation.Token);

        Assert.NotNull(reply);
        Assert.Equal(turn.Response!.MessageId, reply!.MessageId);
        Assert.Equal(AgentMessageKind.Response, reply.Kind);
        Assert.Equal("thesis-fingerprint", reply.EvidenceFingerprint);
        Assert.Equal(turn.Response.Fingerprint, reply.Fingerprint);
    }

    [Fact]
    public async Task APumpStopsOnItsCallersTokenWithoutRunningAnotherTurn()
    {
        var bus = new InProcessAgentMessageBus(new AgentChannelRouter(8), new AgentMessageLedger(16));
        var audit = new InMemoryAgentTurnAuditSink();
        var options = new AgentOptions { Enabled = true, ChannelCapacity = 8, CollaborationTimeoutSeconds = 5 };
        var executor = new AgentTurnExecutor(
            new RecordingAgentModelClient(),
            audit,
            options,
            AgentRoleCatalog.Default,
            new FixedTimeProvider(Now));

        var pump = new AgentBusTurnPump(bus, executor);
        using var cancellation = new CancellationTokenSource();

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.ThesisGuardian,
            PiqAgentRole.RiskAnalyst,
            Guid.NewGuid(),
            "Explain the recorded risk.",
            "risk-fingerprint");

        await bus.PublishAsync(request);

        var turns = 0;

        await foreach (var _ in pump.RunAsync(PiqAgentRole.RiskAnalyst, cancellation.Token))
        {
            turns++;

            break;
        }

        Assert.Equal(1, turns);
        Assert.Single(audit.Records);

        // Once cancelled, the pump yields nothing further: it is a sequence, not a background thread that outlives the
        // caller (DEC-100).
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in pump.RunAsync(PiqAgentRole.RiskAnalyst, cancellation.Token))
            {
                Assert.Fail("A cancelled pump must not run another turn.");
            }
        });
    }

    private static async Task<AgentMessageEnvelope?> ReadOneAsync(
        IAgentMessageBus bus,
        PiqAgentRole role,
        AgentMessageKind kind,
        CancellationToken cancellationToken)
    {
        await foreach (var envelope in bus.SubscribeAsync(role, kind, cancellationToken))
        {
            return envelope;
        }

        return null;
    }
}
