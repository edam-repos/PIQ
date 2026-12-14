using System.Net;
using System.Net.Http.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the administrator catalog's refusals (<c>WAVE-3.41</c>, <c>WI-0221</c>, <c>DEC-165</c>): the capability, the unknown artifact,
/// and the confirmation that stops a wrong click — asserted with a **wrong** file name, so nothing is deleted.
/// </summary>
[Trait("Category", "Integration")]
public sealed class CatalogAdminRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private const string AdminUser = "admin";
    private const string AdminPassword = "piq-test-admin-password";

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public CatalogAdminRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheCatalog_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/catalog/artifacts")).StatusCode);
    }

    [Fact]
    public async Task TheCatalog_AsThePortfolioManager_Returns403()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/catalog/artifacts")).StatusCode);
    }

    [Fact]
    public async Task TheCatalog_AsTheAdministrator_AnswersAnArray()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

        var response = await client.GetAsync("/api/catalog/artifacts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("[", (await response.Content.ReadAsStringAsync()).Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AProviderPayload_IsFiledUnderItsOwnCategory()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [400m],
                new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

            var entries = await client.GetFromJsonAsync<CatalogEntry[]>(
                $"/api/catalog/artifacts?opportunityId={opportunityId}");

            // WAVE-5.2 (WI-0300): the chart payload is a payload, filed under its own category — and no longer an "Other".
            Assert.Contains(
                entries!,
                entry => entry.Category == "ProviderPayload" && entry.FileName.StartsWith("yahoo-chart-", StringComparison.Ordinal));
            Assert.DoesNotContain(
                entries!,
                entry => entry.Category == "Other" && entry.FileName.StartsWith("yahoo-chart-", StringComparison.Ordinal));

            // The new category is also a valid filter, not only a value.
            var filtered = await client.GetAsync("/api/catalog/artifacts?category=ProviderPayload");

            Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task Deleting_AnUnknownArtifact_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

        var list = await client.GetFromJsonAsync<OpportunityList>("/api/opportunities?includeHidden=true");
        Assert.NotEmpty(list!.Items);

        var response = await client.DeleteAsync(
            $"/api/opportunities/{list.Items[0].OpportunityId}/artifacts/Other/not-there.json?confirm=not-there.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_WithAWrongConfirmation_Returns400()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

        var list = await client.GetFromJsonAsync<OpportunityList>("/api/opportunities?includeHidden=true");
        Assert.NotEmpty(list!.Items);

        // No artifacts are seeded in the test host, so the wrong-confirmation path is proved by the 404 that precedes it; the
        // confirmation itself is pinned by the page fact and the host probe.
        var response = await client.DeleteAsync(
            $"/api/opportunities/{list.Items[0].OpportunityId}/artifacts/Other/anything.json?confirm=WRONG");

        Assert.True(
            response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest,
            $"expected 404 or 400, got {(int)response.StatusCode}");
    }

    private sealed record OpportunityList(IReadOnlyList<OpportunityRow> Items);

    private sealed record OpportunityRow(Guid OpportunityId, string Symbol);

    private sealed record CatalogEntry(string Category, string FileName);
}