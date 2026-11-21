using Microsoft.Extensions.DependencyInjection;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Proves <c>WI-0031</c> and <c>WI-0032</c> in the composed host rather than in a hand-built container: the engine the Web
/// API actually boots answers through the deterministic stub, carries the configured queue bound, refuses an attempt to
/// score a thesis or place an order, and lets a role read the record it was contracted to read — and no other.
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

        // The engine is composed from Program.cs, and in Development it answers turns (appsettings.Development.json).
        Assert.True(options.Enabled);

        // No package and no key: whatever the configuration says, the seam resolves to the deterministic stub (DEC-046).
        Assert.IsType<DeterministicAgentModelClient>(_factory.Services.GetRequiredService<IAgentModelClient>());
        Assert.Equal(options.ChannelCapacity, _factory.Services.GetRequiredService<IAgentChannelRouter>().Capacity);

        using var scope = _factory.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<GuardrailedAgentToolRunner>();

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
        using var scope = _factory.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<GuardrailedAgentToolRunner>();
        var toolbox = scope.ServiceProvider.GetRequiredService<IAgentToolbox>();

        // The closed world is exactly the five read tools the platform ships, and nothing that writes is in it.
        Assert.Equal(
            AgentToolNames.All.OrderBy(name => name, StringComparer.OrdinalIgnoreCase),
            toolbox.ToolNames.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));

        var result = await runner.ReadAsync(new AgentToolCall
        {
            ToolName = "Memory.Search",
            RequestedBy = PiqAgentRole.Historian,
            CorrelationId = Guid.NewGuid(),
        });

        Assert.True(result.IsRefused);
        Assert.Contains("every tool in this toolbox reads", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARoleReadsTheRecordItIsContractedToReadAndCannotBorrowAnotherRolesTool()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<GuardrailedAgentToolRunner>();

            // Ingestion materialises the opportunity and its thesis through the single write path, so `read-thesis` has
            // a recorded fact to answer with — and the answer carries the fingerprint of what it read.
            var answered = await runner.ReadAsync(new AgentToolCall
            {
                ToolName = AgentToolNames.ReadThesis,
                RequestedBy = PiqAgentRole.Historian,
                CorrelationId = Guid.NewGuid(),
                Arguments = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["opportunityId"] = opportunityId.ToString(),
                },
            });

            Assert.Equal(AgentToolOutcome.Answered, answered.Outcome);
            Assert.NotEmpty(answered.Evidence);
            Assert.False(string.IsNullOrWhiteSpace(answered.EvidenceFingerprint));

            // The News Analyst's contract names the memory search only: naming the thesis tool does not borrow its reach.
            var borrowed = await runner.ReadAsync(new AgentToolCall
            {
                ToolName = AgentToolNames.ReadThesis,
                RequestedBy = PiqAgentRole.NewsAnalyst,
                CorrelationId = Guid.NewGuid(),
                Arguments = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["opportunityId"] = opportunityId.ToString(),
                },
            });

            Assert.True(borrowed.IsRefused);
            Assert.Contains("NewsAnalystAgent may not call", borrowed.Reason, StringComparison.Ordinal);

            // And a call that names no opportunity is answered as nothing to look for, not as a refusal.
            var unnamed = await runner.ReadAsync(new AgentToolCall
            {
                ToolName = AgentToolNames.ReadThesis,
                RequestedBy = PiqAgentRole.Historian,
                CorrelationId = Guid.NewGuid(),
            });

            Assert.Equal(AgentToolOutcome.NotFound, unnamed.Outcome);
            Assert.Contains("opportunityId", unnamed.Reason, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }
}
