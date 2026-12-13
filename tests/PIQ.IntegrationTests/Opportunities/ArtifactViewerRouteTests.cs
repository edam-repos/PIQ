using System.Net;
using System.Net.Http.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the catalog viewer's refusals and its empty case (<c>WAVE-3.40</c>, <c>WI-0220</c>, <c>DEC-164</c>): the application-token
/// checkpoint, an unknown opportunity, an unknown category, and a real opportunity whose catalog holds nothing.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ArtifactViewerRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public ArtifactViewerRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheArtifactList_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/artifacts")).StatusCode);
    }

    [Fact]
    public async Task TheArtifactList_AnUnknownOpportunity_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/artifacts")).StatusCode);
    }

    [Fact]
    public async Task TheArtifactList_AKnownOpportunity_AnswersAnArray()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var list = await client.GetFromJsonAsync<OpportunityList>("/api/opportunities?includeHidden=true");
        Assert.NotEmpty(list!.Items);

        var response = await client.GetAsync($"/api/opportunities/{list.Items[0].OpportunityId}/artifacts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("[", (await response.Content.ReadAsStringAsync()).Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OneArtifact_AnUnknownCategory_Returns404()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var list = await client.GetFromJsonAsync<OpportunityList>("/api/opportunities?includeHidden=true");
        Assert.NotEmpty(list!.Items);

        var response = await client.GetAsync(
            $"/api/opportunities/{list.Items[0].OpportunityId}/artifacts/NotACategory/file.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed record OpportunityList(IReadOnlyList<OpportunityRow> Items);

    private sealed record OpportunityRow(Guid OpportunityId, string Symbol);
}
