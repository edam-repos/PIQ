using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins the composition the data-source read exposed (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): every connector is registered
/// against the router, not only the first — <c>TryAdd</c> keeps one registration per service type, so the router would see one
/// connector and the SEC, FRED and the news feed would be invisible to <c>Resolve</c>/<c>ResolveAll</c> for ever.
/// </summary>
public sealed class ConnectorRegistrationTests
{
    [Fact]
    public void EveryConnectorReachesTheRouterAndNamesWhetherItIsConfigured()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddPiqConnectors(new ConfigurationBuilder().Build());

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IConnectorProviderRegistry>();
        var availability = registry.Availability;

        var ids = availability.Select(entry => entry.ProviderId).ToHashSet(StringComparer.Ordinal);

        // The five vendors this host knows, each registered once. Yahoo is configured by default; the SEC needs an operator's
        // contact identity (WI-0207), which is why it must still be *listed* — an absent row hides the reason.
        Assert.Contains("yahoo", ids);
        Assert.Contains("sec-edgar", ids);
        Assert.Contains("fred", ids);
        Assert.Contains("finnhub", ids);

        // Six connectors over five vendors: Finnhub serves market data and news as two connectors with one provider id.
        Assert.Equal(6, availability.Count);
        Assert.Contains(availability, entry => entry.ProviderId == "sec-edgar" && !entry.IsConfigured);
    }
}
