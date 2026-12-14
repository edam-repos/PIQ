using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Finnhub is the real-time/indicative provider on the free tier: quotes and news, but no historical bars and
/// a hard minute quota. Its connector must carry the key in a header (never a query string), cap what it
/// returns, and refuse the capability it is not entitled to (PIQ 07 §3).
/// </summary>
public sealed class FinnhubConnectorTests
{
    private const string QuotePayload = """
        { "c": 191.5, "h": 192.0, "l": 189.0, "o": 190.0, "pc": 189.0, "t": 1700006400 }
        """;

    private const string ProfilePayload = """
        {
          "ticker": "AAPL",
          "name": "Apple Inc.",
          "exchange": "NASDAQ NMS - GLOBAL MARKET",
          "finnhubIndustry": "Technology",
          "ipo": "1980-12-12",
          "currency": "USD",
          "country": "US"
        }
        """;

    private const string MarketNewsPayload = """
        [
          {
            "category": "technology",
            "datetime": 1700006400,
            "headline": "Apple ships a new chip",
            "id": 1,
            "related": "AAPL",
            "source": "Reuters",
            "summary": "<p>Apple shipped a new chip.</p>",
            "url": "https://example.test/news/1"
          },
          {
            "category": "technology",
            "datetime": 1700006500,
            "headline": "Second article",
            "id": 2,
            "related": "AAPL",
            "source": "Reuters",
            "summary": "Another.",
            "url": "https://example.test/news/2"
          },
          {
            "category": "technology",
            "datetime": 1700006600,
            "headline": "Third article",
            "id": 3,
            "related": "AAPL",
            "source": "Reuters",
            "summary": "One more.",
            "url": "https://example.test/news/3"
          }
        ]
        """;

    [Fact]
    public async Task GetMarketStatistics_SendsTheKeyAsAHeaderAndMapsTheSnapshot()
    {
        var http = new StubProviderHttpClient().Enqueue(QuotePayload);
        var connector = new FinnhubMarketDataConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetMarketStatisticsAsync(new SecurityLookup("AAPL"), CancellationToken.None);
        var outcome = new FinnhubPayloadReader().Read(response);

        Assert.Equal("finnhub", response.ProviderId);
        Assert.Equal("test-finnhub-key", http.RequestedHeaders[0]!["X-Finnhub-Token"]);
        Assert.DoesNotContain("test-finnhub-key", http.RequestedUris[0], StringComparison.Ordinal);

        var statistics = Assert.IsType<PIQ.Domain.Models.MarketStatistics>(outcome.MarketStatistics);
        Assert.Equal(189.0m, statistics.PreviousClose);
        Assert.Equal(190.0m, statistics.Open);
    }

    [Fact]
    public async Task GetSecurityIdentity_MapsProfile2Payload()
    {
        var http = new StubProviderHttpClient().Enqueue(ProfilePayload);
        var connector = new FinnhubMarketDataConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetSecurityIdentityAsync(new SecurityLookup("AAPL"), CancellationToken.None);
        var outcome = new FinnhubPayloadReader().Read(response);
        var identity = Assert.IsType<PIQ.Domain.Models.SecurityIdentity>(outcome.Identity);

        Assert.Equal("AAPL", identity.Symbol);
        Assert.Equal("Apple Inc.", identity.CompanyName);
        Assert.Equal("US", identity.Country);
        Assert.Equal("USD", identity.Currency);
        Assert.Equal(new DateTime(1980, 12, 12, 0, 0, 0, DateTimeKind.Utc), identity.IPODate);
    }

    [Fact]
    public async Task GetDailyBars_RefusesTheHistoricalCapabilityItIsNotEntitledTo()
    {
        var connector = new FinnhubMarketDataConnector(
            TestConnectorOptions.Create(),
            new StubProviderHttpClient(),
            new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<NotSupportedException>(() => connector.GetDailyBarsAsync(
            new TradeBarRequest(new SecurityLookup("AAPL"), new DateOnly(2024, 1, 2), new DateOnly(2024, 1, 3)),
            CancellationToken.None));

        Assert.Contains("finnhub", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetNews_CapsThePayloadAtTheRequestedMaximum()
    {
        var http = new StubProviderHttpClient().Enqueue(MarketNewsPayload);
        var connector = new FinnhubNewsConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetNewsAsync(
            new NewsRequest(["AAPL"], MaxItems: 1),
            CancellationToken.None);
        var outcome = new FinnhubPayloadReader().Read(response);

        Assert.Equal(ProviderDatasets.FinnhubMarketNews, response.Dataset);
        Assert.Equal("AAPL", response.Symbol);
        var article = Assert.Single(outcome.News);
        Assert.Equal("Apple ships a new chip", article.Headline);
        Assert.Equal("Apple shipped a new chip.", article.Summary);
        Assert.Single(outcome.SearchDocuments);
        Assert.NotNull(outcome.RawPayload);
        Assert.Equal(ContentArtifactCategory.ProviderPayload, outcome.RawPayload!.Category);
        Assert.Contains("/company-news?symbol=AAPL", http.RequestedUris[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnconfiguredConnector_IsHiddenFromTheRouterAndRefusesToCollect()
    {
        var options = TestConnectorOptions.Create(finnhubKey: null);
        var marketData = new FinnhubMarketDataConnector(options, new StubProviderHttpClient(), new FixedTimeProvider());
        var news = new FinnhubNewsConnector(options, new StubProviderHttpClient(), new FixedTimeProvider());
        var registry = new ConnectorProviderRegistry([marketData, news]);

        Assert.False(marketData.IsConfigured);
        Assert.Empty(registry.Profiles);
        Assert.Null(registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Indicative));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => news.GetNewsAsync(new NewsRequest(), CancellationToken.None));
    }
}
