using Microsoft.Extensions.Logging.Abstractions;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;
using PIQ.WebAPI.Hosting;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins <c>WAVE-6.1</c> (<c>WI-0305</c>): the hosted turn loop covers every role, is idle when the engine is disabled, and — when it
/// runs — actually drains a role's inbox and publishes the turn's answer, which is what "a turn actually runs" means.
/// </summary>
public sealed class AgentTurnLoopServiceTests
{
    [Fact]
    public void TheLoopCoversEveryAgentRoleAndNeverThePlatform()
    {
        var roles = AgentTurnLoopService.Roles(AgentRoleCatalog.Default);

        // WAVE-6.1 (WI-0327): the platform raises requests and runs no turn, so the loop must never drain it.
        Assert.Equal(Enum.GetValues<PiqAgentRole>().Count(role => role != PiqAgentRole.Platform), roles.Count);
        Assert.Equal(roles.Count, roles.Distinct().Count());
        Assert.DoesNotContain(PiqAgentRole.Platform, roles);
        Assert.All(
            Enum.GetValues<PiqAgentRole>().Where(role => role != PiqAgentRole.Platform),
            role => Assert.Contains(role, roles));
    }

    [Fact]
    public async Task ADisabledLoopIsIdleAndCompletes()
    {
        var (loop, _, _) = CreateLoop(enabled: false);

        await loop.StartAsync(CancellationToken.None);
        await loop.ExecuteTask!;

        Assert.True(loop.ExecuteTask!.IsCompletedSuccessfully);

        await loop.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task AnEnabledLoopRunsATurnAndPublishesItsAnswer()
    {
        var (loop, bus, sink) = CreateLoop(enabled: true);
        var correlation = Guid.NewGuid();

        await loop.StartAsync(CancellationToken.None);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var reader = Task.Run(
            async () =>
            {
                await foreach (var envelope in bus
                                   .SubscribeAsync(PiqAgentRole.Historian, AgentMessageKind.Response, timeout.Token)
                                   .ConfigureAwait(false))
                {
                    return envelope;
                }

                return null;
            },
            CancellationToken.None);

        await bus.PublishAsync(
            AgentMessageEnvelope.Request(
                PiqAgentRole.Historian,
                PiqAgentRole.OpportunityAnalyst,
                correlation,
                "Explain the recorded composite.",
                string.Empty),
            CancellationToken.None);

        var response = await reader;

        Assert.NotNull(response);
        Assert.Equal(correlation, response!.CorrelationId);
        Assert.Equal(PiqAgentRole.Historian, response.Recipient);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        // WAVE-6.1 (WI-0306): the recorded turn carries the explanation the drawer reads, not only its fingerprint.
        var recorded = Assert.Single(sink.Records);
        Assert.Equal(PiqAgentRole.OpportunityAnalyst, recorded.Role);
        Assert.False(string.IsNullOrWhiteSpace(recorded.AnswerText));

        await loop.StopAsync(CancellationToken.None);
    }

    private static (AgentTurnLoopService Loop, IAgentMessageBus Bus, InMemoryAgentTurnAuditSink Sink) CreateLoop(bool enabled)
    {
        var options = new AgentOptions { Enabled = enabled };
        var bus = new InProcessAgentMessageBus(new AgentChannelRouter(64), new AgentMessageLedger(128));
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = new AgentTurnExecutor(
            new DeterministicAgentModelClient(),
            sink,
            options,
            AgentRoleCatalog.Default,
            TimeProvider.System,
            new AgentTurnBudget(60, 60, null, TimeProvider.System));
        var pump = new AgentBusTurnPump(bus, executor);

        var loop = new AgentTurnLoopService(
            pump,
            AgentRoleCatalog.Default,
            options,
            NullLogger<AgentTurnLoopService>.Instance);

        return (loop, bus, sink);
    }

    [Fact]
    public async Task TheReaderServesNewestFirstAndClampsThePage()
    {
        var sink = new InMemoryAgentTurnAuditSink();

        for (var index = 0; index < 3; index++)
        {
            await sink.RecordAsync(new AgentTurnRecord
            {
                TurnId = Guid.NewGuid(),
                CorrelationId = Guid.NewGuid(),
                Role = PiqAgentRole.Historian,
                Sender = PiqAgentRole.OpportunityAnalyst,
                ModelId = "piq-deterministic-stub",
                RequestFingerprint = "r",
                ResponseFingerprint = "s",
                EvidenceFingerprint = "e",
                Outcome = AgentTurnOutcome.Completed,
                Detail = "Completed.",
                StartedAtUtc = new DateTimeOffset(2026, 12, 14, 12, 0, index, TimeSpan.Zero),
                DurationMilliseconds = index,
            });
        }

        var recent = await sink.ReadRecentAsync(take: 2);

        Assert.Equal(2, recent.Count);
        Assert.True(recent[0].StartedAtUtc > recent[1].StartedAtUtc);
        Assert.Single(await sink.ReadRecentAsync(take: 0));
    }
}