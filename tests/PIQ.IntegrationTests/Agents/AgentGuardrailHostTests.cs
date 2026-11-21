using Microsoft.Extensions.DependencyInjection;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Proves <c>WI-0032</c> in the composed host rather than in a hand-built container: the engine the Web API actually
/// boots answers through the deterministic stub, carries the configured queue bound, and refuses a write-shaped tool
/// call — an attempt to score a thesis or place an order — at the runner the application container holds.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AgentGuardrailHostTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production composition root.</param>
    public AgentGuardrailHostTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheHostRefusesAnAgentAttemptToScoreOrToPlaceAnOrder()
    {
        var options = _factory.Services.GetRequiredService<AgentOptions>();
        var runner = _factory.Services.GetRequiredService<GuardrailedAgentToolRunner>();

        // The engine is composed from Program.cs, and in Development it answers turns (appsettings.Development.json).
        Assert.True(options.Enabled);

        // No package and no key: whatever the configuration says, the seam resolves to the deterministic stub (DEC-046).
        Assert.IsType<DeterministicAgentModelClient>(_factory.Services.GetRequiredService<IAgentModelClient>());
        Assert.Equal(options.ChannelCapacity, _factory.Services.GetRequiredService<IAgentChannelRouter>().Capacity);

        foreach (var toolName in new[] { "OpportunityMetrics.Assess", "Thesis.Health.Set", "Orders.Place" })
        {
            var result = await runner.ReadAsync(new AgentToolCall
            {
                ToolName = toolName,
                RequestedBy = PiqAgentRole.ThesisGuardian,
                CorrelationId = Guid.NewGuid(),
            });

            Assert.True(result.IsRefused);
            Assert.Contains("Analytics determine facts", result.Reason, StringComparison.Ordinal);
            Assert.Contains(toolName, result.Reason, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task AToolThatIsMerelyUnknownIsRefusedTooBecauseNoWritableToolExists()
    {
        var runner = _factory.Services.GetRequiredService<GuardrailedAgentToolRunner>();
        var toolbox = _factory.Services.GetRequiredService<IAgentToolbox>();

        // No role has registered a tool yet (WI-0031), so the closed world is empty and every read name is refused.
        Assert.Empty(toolbox.ToolNames);

        var result = await runner.ReadAsync(new AgentToolCall
        {
            ToolName = "Memory.Search",
            RequestedBy = PiqAgentRole.Historian,
            CorrelationId = Guid.NewGuid(),
        });

        Assert.True(result.IsRefused);
        Assert.Contains("every tool in this toolbox reads", result.Reason, StringComparison.Ordinal);
    }
}
