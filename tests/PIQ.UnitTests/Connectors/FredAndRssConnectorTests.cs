using PIQ.Domain.Connectors;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// FRED and the public RSS/Atom feeds cover macro context and news. Both are unauthenticated-or-keyed public
/// services whose payloads must never leak a credential into provenance and whose XML must be parsed with
/// DTD processing prohibited (PIQ 07 §4, §6).
/// </summary>
public sealed class FredAndRssConnectorTests
{
    private const string ObservationsPayload = """
        {
          "realtime_start": "2024-01-01",
          "realtime_end": "2024-03-01",
          "observations": [
            { "date": "2024-01-01", "value": "5.33" },
            { "date": "2024-02-01", "value": "." },
            { "date": "2024-03-01", "value": "5.25" }
          ]
        }
        """;

    private const string RssPayload = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0">
          <channel>
            <title>Yahoo Finance</title>
            <item>
              <title>Apple &amp; suppliers rally</title>
              <link>https://example.test/news/1</link>
              <pubDate>Fri, 15 Nov 2024 12:00:00 GMT</pubDate>
              <description>&lt;p&gt;Stocks rose on chip demand.&lt;/p&gt;</description>
            </item>
            <item>
              <title>Undated item</title>
              <link>https://example.test/news/2</link>
            </item>
          </channel>
        </rss>
        """;

    private const string AtomPayload = """
        <?xml version="1.0" encoding="utf-8"?>
        <feed xmlns="http://www.w3.org/2005/Atom">
          <title>SEC Press Releases</title>
          <entry>
            <title>SEC adopts a rule</title>
            <link href="https://example.test/press/1" />
            <published>2024-11-14T15:30:00Z</published>
            <summary>The Commission adopted a rule.</summary>
          </entry>
        </feed>
        """;

    [Fact]
    public async Task GetSeries_MapsObservationsAndSkipsUnpublishedValues()
    {
        var http = new StubProviderHttpClient().Enqueue(ObservationsPayload);
        var connector = new FredConnector(TestConnectorOptions.Create(), http, new FixedTimeProvider());

        var response = await connector.GetSeriesAsync(
            new MacroSeriesRequest(["DFF"], new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 1)),
            CancellationToken.None);
        var outcome = new FredPayloadReader().Read(response);

        Assert.Equal(ProviderDatasets.FredObservations, response.Dataset);
        Assert.Equal(DataCategory.Macroeconomic, response.Category);
        Assert.Equal("DFF", response.Symbol);
        Assert.Equal(2, outcome.IndustryEvents.Count);
        Assert.Contains(outcome.Warnings, warning => warning.Contains("no observation published", StringComparison.Ordinal));
        Assert.Equal("Macroeconomic", outcome.IndustryEvents[0].EventType);
        Assert.Contains("DFF observed 5.33.", outcome.IndustryEvents[0].Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSeries_KeepsTheApiKeyOutOfProvenance()
    {
        var http = new StubProviderHttpClient().Enqueue(ObservationsPayload);
        var connector = new FredConnector(TestConnectorOptions.Create(), http, new FixedTimeProvider());

        var response = await connector.GetSeriesAsync(
            new MacroSeriesRequest(["DFF"], new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 1)),
            CancellationToken.None);

        Assert.Contains("test-fred-key", http.RequestedUris[0], StringComparison.Ordinal);
        Assert.NotNull(response.Provenance.SourceUri);
        Assert.DoesNotContain("test-fred-key", response.Provenance.SourceUri!, StringComparison.Ordinal);
        Assert.Contains("api_key=***", response.Provenance.SourceUri!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSeries_RefusesMoreThanOneSeriesPerCall()
    {
        var connector = new FredConnector(
            TestConnectorOptions.Create(),
            new StubProviderHttpClient(),
            new FixedTimeProvider());

        await Assert.ThrowsAsync<ArgumentException>(() => connector.GetSeriesAsync(
            new MacroSeriesRequest(["DFF", "UNRATE"], new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 1)),
            CancellationToken.None));
    }

    [Fact]
    public async Task GetNews_ParsesRssAndKeepsPerFeedProvenance()
    {
        var http = new StubProviderHttpClient().Enqueue(RssPayload);
        var connector = new NewsRssConnector(
            TestConnectorOptions.Create(feeds: ("Yahoo Finance", "https://feeds.test/yahoo.xml")),
            http,
            new FixedTimeProvider());

        var response = await connector.GetNewsAsync(new NewsRequest(Feed: "Yahoo Finance"), CancellationToken.None);
        var outcome = new RssPayloadReader().Read(response);

        Assert.Equal("https://feeds.test/yahoo.xml", http.RequestedUris[0]);
        Assert.Equal("rss:Yahoo Finance", response.Provenance.Feed);
        var article = Assert.Single(outcome.News);
        Assert.Equal("Apple & suppliers rally", article.Headline);
        Assert.Equal("Stocks rose on chip demand.", article.Summary);
        Assert.Equal("Yahoo Finance", article.Source);
        Assert.Single(outcome.SearchDocuments);
        Assert.NotNull(outcome.RawPayload);
        Assert.Contains(outcome.Warnings, warning => warning.Contains("missing title or publication date", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetNews_ParsesAtomEntries()
    {
        var http = new StubProviderHttpClient().Enqueue(AtomPayload);
        var connector = new NewsRssConnector(
            TestConnectorOptions.Create(feeds: ("SEC Press Releases", "https://feeds.test/sec.xml")),
            http,
            new FixedTimeProvider());

        var response = await connector.GetNewsAsync(new NewsRequest(), CancellationToken.None);
        var outcome = new RssPayloadReader().Read(response);

        var article = Assert.Single(outcome.News);
        Assert.Equal("SEC adopts a rule", article.Headline);
        Assert.Equal("SEC Press Releases", article.Source);
        Assert.Equal("https://example.test/press/1", outcome.SearchDocuments[0].SourceUri);
    }

    [Fact]
    public async Task GetNews_RefusesToExpandExternalEntities()
    {
        const string hostile = """
            <?xml version="1.0"?>
            <!DOCTYPE rss [ <!ENTITY leak SYSTEM "file:///c:/windows/win.ini"> ]>
            <rss version="2.0"><channel><item><title>&leak;</title></item></channel></rss>
            """;

        var http = new StubProviderHttpClient().Enqueue(hostile);
        var connector = new NewsRssConnector(
            TestConnectorOptions.Create(feeds: ("Hostile Feed", "https://feeds.test/hostile.xml")),
            http,
            new FixedTimeProvider());

        var response = await connector.GetNewsAsync(new NewsRequest(), CancellationToken.None);

        var exception = Assert.Throws<ProviderPayloadException>(() => new RssPayloadReader().Read(response));
        Assert.Contains("not valid XML", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfiguredFeeds_AreExposedAsNamesForScheduling()
    {
        var connector = new NewsRssConnector(
            TestConnectorOptions.Create(
                "test-finnhub-key",
                "test-fred-key",
                "PIQ.Tests contact@example.com",
                ("Yahoo Finance", "https://feeds.test/yahoo.xml"),
                ("SEC Press Releases", "https://feeds.test/sec.xml")),
            new StubProviderHttpClient(),
            new FixedTimeProvider());

        Assert.Equal(["Yahoo Finance", "SEC Press Releases"], connector.Feeds);
    }
}
