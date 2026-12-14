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
    public void TheLoopCoversEveryRoleInTheCatalog()
    {
        var roles = AgentTurnLoopService.Roles(AgentRoleCatalog.Default);

        Assert.Equal(Enum.GetValues<PiqAgentRole>().Length, roles.Count);
        Assert.Equal(roles.Count, roles.Distinct().Count());
        Assert.All(Enum.GetValues<PiqAgentRole>(), role => Assert.Contains(role, roles));
    }

    [Fact]
    public async Task ADisabledLoopIsIdleAndCompletes()
    {
        var (loop, _) = CreateLoop(enabled: false);

        await loop.StartAsync(CancellationToken.None);
        await loop.ExecuteTask!;

        Assert.True(loop.ExecuteTask!.IsCompletedSuccessfully);

        await loop.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task AnEnabledLoopRunsATurnAndPublishesItsAnswer()
    {
        var (loop, bus) = CreateLoop(enabled: true);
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

        await loop.StopAsync(CancellationToken.None);
    }

    private static (AgentTurnLoopService Loop, IAgentMessageBus Bus) CreateLoop(bool enabled)
    {
        var options = new AgentOptions { Enabled = enabled };
        var bus = new InProcessAgentMessageBus(new AgentChannelRouter(64), new AgentMessageLedger(128));
        var executor = new AgentTurnExecutor(
            new DeterministicAgentModelClient(),
            new InMemoryAgentTurnAuditSink(),
            options,
            AgentRoleCatalog.Default,
            TimeProvider.System);
        var pump = new AgentBusTurnPump(bus, executor);

        var loop = new AgentTurnLoopService(
            pump,
            AgentRoleCatalog.Default,
            options,
            NullLogger<AgentTurnLoopService>.Instance);

        return (loop, bus);
    }
}
