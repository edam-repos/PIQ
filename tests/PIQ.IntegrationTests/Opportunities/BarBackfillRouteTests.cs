using System.Net;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the backfill route's refusals against the real host (<c>WAVE-3.28</c>, <c>DEC-152</c>): the application-token
/// checkpoint, the capability check, the unknown identifier and the span guard. The successful backfill calls a provider, so it
/// is proved against the running host rather than here.
/// </summary>
[Trait("Category", "Integration")]
public sealed class BarBackfillRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public BarBackfillRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Backfill_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/backfill?years=5", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Backfill_AsTheAnalyst_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/backfill?years=5", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Backfill_AnUnknownIdentifier_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/backfill?years=5", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Backfill_ASpanOutsideOneToTenYears_Returns400()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsync($"/api/opportunities/{Guid.NewGuid()}/backfill?years=99", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
