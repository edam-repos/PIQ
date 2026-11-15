using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// The router is the mechanism that keeps PIQ provider-agnostic: callers ask for a capability, never a vendor,
/// and a connector without credentials disappears from resolution while staying visible in availability
/// (PIQ 07 §3, §6).
/// </summary>
public sealed class ProviderRegistryTests
{
    private static ProviderCapabilityProfile Adjusted() =>
        TestProfiles.MarketData(
            "alpha",
            ProviderCapability.Delayed | ProviderCapability.Adjusted,
            ["eod-bars"]);

    private static ProviderCapabilityProfile RealTime() =>
        TestProfiles.MarketData("beta", ProviderCapability.RealTime | ProviderCapability.Indicative, ["quote"]);

    [Fact]
    public void Profiles_HidesConnectorsThatAreNotConfigured()
    {
        var registry = new ConnectorProviderRegistry(
        [
            new StubMarketDataProvider(Adjusted()),
            new StubMarketDataProvider(RealTime(), isConfigured: false),
        ]);

        Assert.Equal(["alpha"], registry.Profiles.Select(profile => profile.ProviderId));
    }

    [Fact]
    public void Availability_ReportsUnconfiguredConnectorsSoTheGapIsVisible()
    {
        var registry = new ConnectorProviderRegistry(
        [
            new StubMarketDataProvider(Adjusted()),
            new StubMarketDataProvider(RealTime(), isConfigured: false),
        ]);

        var availability = registry.Availability;

        Assert.Equal(2, availability.Count);
        Assert.False(availability.Single(entry => entry.ProviderId == "beta").IsConfigured);
        Assert.True(availability.Single(entry => entry.ProviderId == "alpha").IsConfigured);
    }

    [Fact]
    public void Resolve_SelectsOnCapabilityRatherThanRegistrationOrder()
    {
        var registry = new ConnectorProviderRegistry(
        [
            new StubMarketDataProvider(RealTime()),
            new StubMarketDataProvider(Adjusted()),
        ]);

        var resolved = registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Adjusted);

        Assert.NotNull(resolved);
        Assert.Equal("alpha", resolved.Profile.ProviderId);
    }

    [Fact]
    public void Resolve_RequiresEveryDeclaredCapability()
    {
        var registry = new ConnectorProviderRegistry([new StubMarketDataProvider(Adjusted())]);

        Assert.Null(registry.Resolve<IMarketDataProvider>(
            DataCategory.MarketData,
            ProviderCapability.Adjusted | ProviderCapability.Consolidated));
    }

    [Fact]
    public void Resolve_ReturnsNullForACategoryNobodyServes()
    {
        var registry = new ConnectorProviderRegistry([new StubMarketDataProvider(Adjusted())]);

        Assert.Null(registry.Resolve<IMarketDataProvider>(DataCategory.News, ProviderCapability.Delayed));
    }

    [Fact]
    public void ResolveAll_ReturnsConfiguredProvidersInRegistrationOrder()
    {
        var registry = new ConnectorProviderRegistry(
        [
            new StubMarketDataProvider(RealTime()),
            new StubMarketDataProvider(Adjusted(), isConfigured: false),
            new StubMarketDataProvider(Adjusted()),
        ]);

        var resolved = registry.ResolveAll<IMarketDataProvider>(DataCategory.MarketData);

        Assert.Equal(["beta", "alpha"], resolved.Select(provider => provider.Profile.ProviderId));
    }
}
