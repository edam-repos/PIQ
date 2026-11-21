using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the composition root and configuration of WI-0030: the engine resolves from the container, the queue bound comes
/// from <c>PIQ:Agents:Channels:Capacity</c>, a value that would produce an engine nobody can reason about is refused
/// rather than silently defaulted, and a per-role temperature ceiling can only tighten the platform's.
/// </summary>
public sealed class AgentEngineRegistrationTests
{
    [Fact]
    public void TheEngineResolvesFromTheContainerWithTheConfiguredCapacity()
    {
        var configuration = Configuration(
            (AgentOptions.SectionName + ":Enabled", "true"),
            (AgentOptions.SectionName + ":Channels:Capacity", "7"),
            (AgentOptions.SectionName + ":TurnTimeoutSeconds", "30"));

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddPiqAgentEngine(configuration);

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<AgentOptions>();

        Assert.True(options.Enabled);
        Assert.Equal(7, options.ChannelCapacity);
        Assert.Equal(30, options.TurnTimeoutSeconds);
        Assert.Equal(7, provider.GetRequiredService<IAgentChannelRouter>().Capacity);

        // No package, no key, no network: the shipped answerer is the deterministic stub (DEC-046).
        Assert.IsType<DeterministicAgentModelClient>(provider.GetRequiredService<IAgentModelClient>());
        Assert.IsType<InMemoryAgentTurnAuditSink>(provider.GetRequiredService<IAgentTurnAuditSink>());
        Assert.NotNull(provider.GetRequiredService<AgentTurnExecutor>());
        Assert.NotNull(provider.GetRequiredService<AgentTurnDispatcher>());
        Assert.Same(AgentRoleCatalog.Default, provider.GetRequiredService<IAgentRoleCatalog>());

        // The tools and the guardrail are scoped: a tool reads through the request's unit of work, so the toolbox is
        // resolved per scope. This container has no persistence layer, so the tools are asserted by registration here and
        // instantiated in the host test (AgentGuardrailHostTests), where their repositories exist.
        var tools = services.Where(descriptor => descriptor.ServiceType == typeof(IAgentReadTool)).ToArray();

        Assert.Equal(5, tools.Length);
        Assert.All(tools, descriptor => Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime));
        Assert.Equal(5, tools.Select(descriptor => descriptor.ImplementationType).Distinct().Count());

        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(GuardrailedAgentToolRunner) &&
                          descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AnEngineWithNoRoleCeilingConfiguredUsesThePlatformCeiling()
    {
        var options = AgentEngineServiceCollectionExtensions.CreateOptions(Configuration());

        Assert.False(options.Enabled);
        Assert.Equal(AgentOptions.DefaultChannelCapacity, options.ChannelCapacity);
        Assert.Equal(AgentOptions.DefaultTurnTimeoutSeconds, options.TurnTimeoutSeconds);
        Assert.Equal(DeterministicAgentModelClient.Identifier, options.ModelClientId);
        Assert.Equal(AgentOptions.DefaultTemperatureCeiling, options.TemperatureCeilingFor(PiqAgentRole.Historian));
    }

    [Fact]
    public void AZeroCapacityIsRefusedRatherThanDefaulted()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            AgentEngineServiceCollectionExtensions.CreateOptions(
                Configuration((AgentOptions.SectionName + ":Channels:Capacity", "0"))));

        Assert.Contains("Channels:Capacity", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARoleCeilingCanOnlyTightenThePlatformCeiling()
    {
        var options = AgentEngineServiceCollectionExtensions.CreateOptions(Configuration(
            (AgentOptions.SectionName + ":TemperatureCeiling", "0.2"),
            (AgentOptions.SectionName + ":TemperatureCeilings:Historian", "0.05"),
            (AgentOptions.SectionName + ":TemperatureCeilings:NewsAnalyst", "0.9")));

        Assert.Equal(0.05m, options.TemperatureCeilingFor(PiqAgentRole.Historian));
        Assert.Equal(0.2m, options.TemperatureCeilingFor(PiqAgentRole.NewsAnalyst));
        Assert.Equal(0.2m, options.TemperatureCeilingFor(PiqAgentRole.OpportunityAnalyst));
    }

    [Fact]
    public void ACeilingThatNamesNoRoleIsRefused()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            AgentEngineServiceCollectionExtensions.CreateOptions(
                Configuration((AgentOptions.SectionName + ":TemperatureCeilings:Quarterback", "0.1"))));

        Assert.Contains("Quarterback", exception.Message, StringComparison.Ordinal);
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(pair => pair.Key, pair => (string?)pair.Value))
            .Build();
}


