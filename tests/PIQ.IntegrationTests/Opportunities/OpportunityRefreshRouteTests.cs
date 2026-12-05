using System.Net;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the refresh route's refusals against the real host (<c>WAVE-3.27</c>, <c>DEC-151</c>): the application-token
/// checkpoint, the capability check and the unknown identifier. The successful refresh calls the configured providers, so it
/// is proved against the running host rather than in this suite, which must not depend on a network call.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityRefreshRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityRefreshRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Refresh_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/refresh", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_AsTheAnalyst_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/refresh", content: null);

        // The analyst holds Opportunity.Read, not Opportunity.Update.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_AnUnknownIdentifier_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/refresh", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
