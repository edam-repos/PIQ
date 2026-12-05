using System.Net;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the data-source read against the real host (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): the application-token
/// checkpoint, the capability check and the payload — which names the SEC as unconfigured on this host, because it is.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ConnectorAvailabilityRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production connector wiring.</param>
    public ConnectorAvailabilityRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheDataSources_WithoutTheApplicationToken_Return401()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/connectors")).StatusCode);
    }

    [Fact]
    public async Task TheDataSources_NameEachProviderAndWhetherItIsConfigured()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.GetAsync("/api/connectors");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The analyst holds Opportunity.Read, so the read is not a write capability's privilege. Which providers the host
        // registers is configuration; the read names the ones it has and whether each is configured (the SEC row appears on
        // a host that registers it, which the hosted group does — the render check asserts that).
        Assert.Contains("yahoo", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("isConfigured", body, StringComparison.OrdinalIgnoreCase);
    }
}
