using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Opportunities;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves <c>WI-0265</c> over HTTP: the list serves only rows that are usable securities, its total agrees with the page,
/// the gates can ask for the rest with <c>includeHidden</c>, and a hidden row is not reachable by identifier either.
/// </summary>
/// <remarks>
/// The suite makes its own hidden row rather than relying on the platform fixture, which lives in the hosted group and
/// not in the integration store: a security whose identity never resolved an exchange is exactly what the rule hides.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class VisibilityRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public VisibilityRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheListServesOnlyUsableSecuritiesAndItsTotalAgrees()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var hiddenSymbol = CanonicalSeed.NewSymbol();

        try
        {
            await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var hiddenId = await CanonicalSeed.CreateOpportunityAsync(_factory, hiddenSymbol);
            await CanonicalSeed.SetExchangeAsync(_factory, hiddenId, null);

            using var client = await AnalystAsync();

            var page = await client.GetFromJsonAsync<OpportunityPageModel>("/api/opportunities?take=200", Options);

            Assert.NotNull(page);
            Assert.Equal(page!.TotalCount, page.Items.Count);
            Assert.All(page.Items, item => Assert.False(string.IsNullOrWhiteSpace(item.Exchange)));
            Assert.Contains(page.Items, item => item.Symbol == symbol);
            Assert.DoesNotContain(page.Items, item => item.Symbol == hiddenSymbol);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
            await CanonicalSeed.DeleteAsync(_factory, hiddenSymbol);
        }
    }

    [Fact]
    public async Task AHiddenRowIsNotReachableByIdentifierUnlessTheGateAsks()
    {
        var hiddenSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var hiddenId = await CanonicalSeed.CreateOpportunityAsync(_factory, hiddenSymbol);
            await CanonicalSeed.SetExchangeAsync(_factory, hiddenId, null);

            using var client = await AnalystAsync();

            var byId = await client.GetAsync($"/api/opportunities/{hiddenId}");
            Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);

            var withFlag = await client.GetAsync($"/api/opportunities/{hiddenId}?includeHidden=true");
            Assert.Equal(HttpStatusCode.OK, withFlag.StatusCode);

            // And the gates can find it by symbol, which is how the smoke and render tools address the fixture.
            var named = await client.GetFromJsonAsync<OpportunityPageModel>(
                $"/api/opportunities?symbol={hiddenSymbol}&includeHidden=true&take=5",
                Options);

            Assert.NotNull(named);
            Assert.Single(named!.Items);

            var visibleOnly = await client.GetFromJsonAsync<OpportunityPageModel>(
                $"/api/opportunities?symbol={hiddenSymbol}&take=5",
                Options);

            Assert.NotNull(visibleOnly);
            Assert.Empty(visibleOnly!.Items);
            Assert.Equal(0, visibleOnly.TotalCount);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, hiddenSymbol);
        }
    }

    [Fact]
    public async Task AVisibleTickerIsUnaffectedByTheRule()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await AnalystAsync();

            var detail = await client.GetAsync($"/api/opportunities/{opportunityId}");
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
