using System.Net;
using System.Net.Http.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the purge route's refusals against the real host (<c>WAVE-3.37</c>, <c>WI-0196</c>, <c>DEC-153</c>): the application-token
/// checkpoint, the administration capability, the unknown identifier, and the typed confirmation — which is asserted against a real
/// record with a **wrong** confirmation, so the test destroys nothing.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityPurgeRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private const string AdminUser = "admin";
    private const string AdminPassword = "piq-test-admin-password";

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public OpportunityPurgeRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Purge_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.DeleteAsync($"/api/opportunities/{Guid.NewGuid()}?confirm=X");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Purge_AsThePortfolioManager_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.DeleteAsync($"/api/opportunities/{Guid.NewGuid()}?confirm=X");

        // Administration.Manage is the administrator's; archive is the portfolio manager's reversible act.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Purge_AnUnknownIdentifier_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            AdminUser,
            AdminPassword);

        var response = await client.DeleteAsync($"/api/opportunities/{Guid.NewGuid()}?confirm=X");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Purge_WithAWrongConfirmation_Returns400AndDestroysNothing()
    {
        using var reader = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var list = await reader.GetFromJsonAsync<OpportunityList>("/api/opportunities?includeHidden=true");
        Assert.NotEmpty(list!.Items);
        var target = list.Items[0];

        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            AdminUser,
            AdminPassword);

        var response = await client.DeleteAsync(
            $"/api/opportunities/{target.OpportunityId}?confirm=NOT-THE-TICKER");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // The record is still there: the confirmation is what stops a wrong click from erasing it.
        var stillThere = await client.GetAsync($"/api/opportunities/{target.OpportunityId}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    private sealed record OpportunityList(IReadOnlyList<OpportunityRow> Items);

    private sealed record OpportunityRow(Guid OpportunityId, string Symbol);
}
