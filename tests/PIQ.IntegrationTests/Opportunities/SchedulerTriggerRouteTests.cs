using System.Net;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the scheduler trigger's refusals (<c>WAVE-3.34</c>, <c>DEC-158</c>): only an administration principal may ask for a job to
/// run now. The successful trigger needs the scheduler, so it is proved against the running host.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SchedulerTriggerRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public SchedulerTriggerRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Trigger_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/scheduler/trigger/piq-tier-refresh", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Trigger_AsThePortfolioManager_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsync("/api/scheduler/trigger/piq-tier-refresh", content: null);

        // Administration.Manage is not part of the portfolio manager's capability set.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
