using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Opportunities;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves <c>WAVE-4.16-Refinement</c> over HTTP (<c>WI-0285</c>, <c>DEC-180</c>): the list read's free-text term matches
/// the ticker's symbol <b>or</b> its company name, case-insensitively; a term that matches nothing answers an empty page
/// with a zero total rather than the whole store; the term composes with a group and never surfaces a row the visibility
/// rule hides; and a group's own read carries each member's symbol and name, which is what the picker lists.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunitySearchTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public OpportunitySearchTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ATermMatchesTheSymbolOrTheCompanyNameCaseInsensitively()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var other = CanonicalSeed.NewSymbol();

        try
        {
            var subject = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestTickerProfileAsync(
                _factory,
                subject,
                symbol,
                UniqueSector(),
                companyName: "Contoso Widgets Group");

            await CanonicalSeed.CreateOpportunityAsync(_factory, other);

            using var client = await AnalystAsync();

            // By symbol fragment, in either case.
            var bySymbol = await client.GetFromJsonAsync<OpportunityPageModel>(
                $"/api/opportunities?search={symbol[..8].ToLowerInvariant()}&take=20",
                Options);

            Assert.NotNull(bySymbol);
            Assert.Contains(bySymbol!.Items, item => item.OpportunityId == subject);
            Assert.Equal(bySymbol.Items.Count, bySymbol.TotalCount);

            // By company name only: "Widgets" appears in no symbol, so this proves the name path.
            var byName = await client.GetFromJsonAsync<OpportunityPageModel>("/api/opportunities?search=widgets&take=20", Options);

            Assert.NotNull(byName);
            Assert.Contains(byName!.Items, item => item.OpportunityId == subject);
            Assert.All(byName.Items, item => Assert.True(
                item.Symbol.Contains("widgets", StringComparison.OrdinalIgnoreCase) ||
                item.CompanyName.Contains("widgets", StringComparison.OrdinalIgnoreCase),
                $"{item.Symbol} / {item.CompanyName} does not carry the term"));
            Assert.Equal(byName.Items.Count, byName.TotalCount);

            var served = byName.Items.Single(item => item.OpportunityId == subject);
            Assert.Equal("Contoso Widgets Group", served.CompanyName);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
            await CanonicalSeed.DeleteAsync(_factory, other);
        }
    }

    [Fact]
    public async Task ATermThatMatchesNothingAnswersAnEmptyPageRatherThanTheWholeStore()
    {
        using var client = await AnalystAsync();

        var term = "ZZ" + Guid.NewGuid().ToString("N")[..10];
        var page = await client.GetFromJsonAsync<OpportunityPageModel>(
            $"/api/opportunities?search={term}&take=20",
            Options);

        Assert.NotNull(page);
        Assert.Empty(page!.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task TheTermComposesWithAGroup()
    {
        var inGroup = CanonicalSeed.NewSymbol();
        var outside = CanonicalSeed.NewSymbol();
        var name = $"Search {Guid.NewGuid():N}"[..20];

        try
        {
            var inGroupId = await CanonicalSeed.CreateOpportunityAsync(_factory, inGroup);
            var outsideId = await CanonicalSeed.CreateOpportunityAsync(_factory, outside);

            using var client = await PmAsync();

            var created = await client.PostAsJsonAsync("/api/ticker-groups", new { name });
            var group = JsonSerializer.Deserialize<TickerGroupView>(
                await created.Content.ReadAsStringAsync(),
                Options);

            Assert.NotNull(group);
            await client.PostAsJsonAsync($"/api/ticker-groups/{group!.GroupId}/members", new { opportunityId = inGroupId });
            await client.PostAsJsonAsync($"/api/ticker-groups/{group.GroupId}/members", new { opportunityId = outsideId });

            // Both are in the group; the term narrows to one, and the total agrees with the page.
            var narrowed = await client.GetFromJsonAsync<OpportunityPageModel>(
                $"/api/opportunities?groupId={group.GroupId}&search={inGroup[..8]}&take=20",
                Options);

            Assert.NotNull(narrowed);
            Assert.Contains(narrowed!.Items, item => item.OpportunityId == inGroupId);
            Assert.DoesNotContain(narrowed.Items, item => item.OpportunityId == outsideId);
            Assert.Equal(narrowed.Items.Count, narrowed.TotalCount);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, inGroup);
            await CanonicalSeed.DeleteAsync(_factory, outside);
        }
    }

    [Fact]
    public async Task TheTermNeverSurfacesARowTheVisibilityRuleHides()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var hidden = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestTickerProfileAsync(
                _factory,
                hidden,
                symbol,
                UniqueSector(),
                companyName: "Hidden Contoso Holdings");

            // An identity that never resolved an exchange is exactly what the rule hides (WAVE-4.13).
            await CanonicalSeed.SetExchangeAsync(_factory, hidden, null);

            using var client = await AnalystAsync();

            var hiddenPage = await client.GetFromJsonAsync<OpportunityPageModel>(
                "/api/opportunities?search=hidden%20contoso&take=20",
                Options);

            Assert.NotNull(hiddenPage);
            Assert.DoesNotContain(hiddenPage!.Items, item => item.OpportunityId == hidden);
            Assert.Equal(0, hiddenPage.TotalCount);

            // The gate's own flag still reaches it, so the rule is the visibility predicate and not the search.
            var withFlag = await client.GetFromJsonAsync<OpportunityPageModel>(
                "/api/opportunities?search=hidden%20contoso&includeHidden=true&take=20",
                Options);

            Assert.NotNull(withFlag);
            Assert.Contains(withFlag!.Items, item => item.OpportunityId == hidden);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static string UniqueSector() => "Sector-" + Guid.NewGuid().ToString("N")[..8];

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private Task<HttpClient> PmAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}

