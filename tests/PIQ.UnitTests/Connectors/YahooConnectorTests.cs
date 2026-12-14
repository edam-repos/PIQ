using System.Net;
using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Domain.Normalization;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Yahoo Finance is the only place its field names exist: these tests pin the mapping from chart v8, quote
/// v7 and search v1 payloads to canonical market data, so a schema change surfaces as a failing test rather
/// than as silently empty charts (PIQ 07 §5.1).
/// </summary>
public sealed class YahooConnectorTests
{
    private const string ChartPayload = """
        {
          "chart": {
            "result": [
              {
                "meta": { "symbol": "AAPL", "regularMarketPrice": 191.5 },
                "timestamp": [ 1700006400, 1700092800 ],
                "events": {
                  "dividends": { "1700092800": { "amount": 0.24, "date": 1700092800 } },
                  "splits": { "1700092800": { "numerator": 4, "denominator": 1, "date": 1700092800 } }
                },
                "indicators": {
                  "quote": [
                    {
                      "open": [ 189.0, 190.0 ],
                      "high": [ 191.0, 192.0 ],
                      "low": [ 188.0, 189.5 ],
                      "close": [ 190.0, 191.5 ],
                      "volume": [ 1000000, 2000000 ]
                    }
                  ],
                  "adjclose": [ { "adjclose": [ 189.5, 191.0 ] } ]
                }
              }
            ],
            "error": null
          }
        }
        """;

    private const string QuotePayload = """
        {
          "quoteResponse": {
            "result": [
              {
                "symbol": "AAPL",
                "regularMarketPreviousClose": 189.0,
                "regularMarketOpen": 190.0,
                "bid": 191.0,
                "ask": 191.1,
                "fiftyTwoWeekHigh": 200.0,
                "fiftyTwoWeekLow": 150.0,
                "marketCap": 3000000000000,
                "beta": 1.3,
                "trailingPE": 29.5,
                "epsTrailingTwelveMonths": 6.4,
                "dividendYield": 0.5,
                "targetMeanPrice": 205.0
              }
            ],
            "error": null
          }
        }
        """;

    private const string SearchPayload = """
        {
          "quotes": [
            {
              "symbol": "AAPL",
              "longname": "Apple Inc.",
              "exchDisp": "NASDAQ",
              "quoteType": "EQUITY",
              "sector": "Technology",
              "industry": "Consumer Electronics"
            }
          ]
        }
        """;

    [Fact]
    public async Task GetDailyBars_MapsChartPayloadToTradeBars()
    {
        var http = new StubProviderHttpClient().Enqueue(ChartPayload);
        var connector = CreateConnector(http);

        var response = await connector.GetDailyBarsAsync(
            new TradeBarRequest(new SecurityLookup("aapl"), new DateOnly(2023, 11, 15), new DateOnly(2023, 11, 16)),
            CancellationToken.None);

        Assert.Equal("yahoo", response.ProviderId);
        Assert.Equal(DataCategory.MarketData, response.Category);
        Assert.Equal(ProviderDatasets.YahooDailyBars, response.Dataset);
        Assert.Equal("AAPL", response.Symbol);
        Assert.StartsWith("chart-v8", response.Provenance.Feed, StringComparison.Ordinal);
        Assert.StartsWith("https://yahoo.test/v8/finance/chart/AAPL", http.RequestedUris[0], StringComparison.Ordinal);

        var outcome = new YahooPayloadReader().Read(response);

        Assert.Equal(2, outcome.TradeBars.Count);
        Assert.Empty(outcome.Warnings);

        var first = outcome.TradeBars[0];
        Assert.Equal(new DateTime(2023, 11, 15, 0, 0, 0, DateTimeKind.Utc), first.TradingDate);
        Assert.Equal(190.0m, first.Close);
        Assert.Equal(189.5m, first.AdjustedClose);
        Assert.Equal(1000000L, first.Volume);
        Assert.Equal(0m, first.Dividend);

        var second = outcome.TradeBars[1];
        Assert.Equal(new DateTime(2023, 11, 16, 0, 0, 0, DateTimeKind.Utc), second.TradingDate);
        Assert.Equal(0.24m, second.Dividend);
        Assert.Equal(4m, second.SplitRatio);
    }

    [Fact]
    public async Task GetDailyBars_QuotesSymbolIntoTheYahooUri()
    {
        var http = new StubProviderHttpClient().Enqueue(ChartPayload);
        var connector = CreateConnector(http);

        await connector.GetDailyBarsAsync(
            new TradeBarRequest(new SecurityLookup("msft"), new DateOnly(2024, 1, 2), new DateOnly(2024, 1, 3)),
            CancellationToken.None);

        Assert.Contains("/v8/finance/chart/MSFT", http.RequestedUris[0], StringComparison.Ordinal);
        Assert.Contains("interval=1d", http.RequestedUris[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Read_ReportsMissingCloseAsAWarningRatherThanAZeroPrice()
    {
        const string payload = """
            {
              "chart": {
                "result": [
                  {
                    "meta": { "symbol": "AAPL" },
                    "timestamp": [ 1700006400, 1700092800 ],
                    "indicators": { "quote": [ { "close": [ 190.0 ] } ] }
                  }
                ],
                "error": null
              }
            }
            """;

        var response = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooDailyBars,
            Payload = payload,
            Symbol = "AAPL",
            Provenance = TestProvenance.Create("yahoo"),
        };

        var outcome = new YahooPayloadReader().Read(response);

        // WAVE-5.2 (WI-0300): a raw provider payload is filed under its own category, not among research artifacts.
        Assert.Equal(ContentArtifactCategory.ProviderPayload, Assert.IsType<RawPayloadArtifact>(outcome.RawPayload).Category);

        var bar = Assert.Single(outcome.TradeBars);
        Assert.Equal(190.0m, bar.Close);
        Assert.Contains(outcome.Warnings, warning => warning.Contains("no close price", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetMarketStatistics_MapsQuotePayloadToTheCanonicalSnapshot()
    {
        // The quote is crumbed now (WI-0208): the consent host 404s and sets the cookie, getcrumb names the token.
        var http = new StubProviderHttpClient()
            .Throw(new ProviderTransportException("consent", "yahoo", "https://fc.yahoo.com", HttpStatusCode.NotFound))
            .Enqueue("crumb-1")
            .Enqueue(QuotePayload);
        var connector = CreateConnector(http);

        var response = await connector.GetMarketStatisticsAsync(
            new SecurityLookup("AAPL"),
            CancellationToken.None);
        var outcome = new YahooPayloadReader().Read(response);

        Assert.Equal(ProviderDatasets.YahooQuote, response.Dataset);
        var statistics = Assert.IsType<PIQ.Domain.Models.MarketStatistics>(outcome.MarketStatistics);
        Assert.Equal(189.0m, statistics.PreviousClose);
        Assert.Equal(190.0m, statistics.Open);
        Assert.Equal(191.0m, statistics.Bid);
        Assert.Equal(191.1m, statistics.Ask);
        Assert.Equal(200.0m, statistics.YearHigh);
        Assert.Equal(150.0m, statistics.YearLow);
        Assert.Equal(3000000000000m, statistics.MarketCap);
        Assert.Equal(1.3m, statistics.Beta);
        Assert.Equal(29.5m, statistics.PERatio);
        Assert.Equal(6.4m, statistics.EPS);
        Assert.Equal(0.5m, statistics.DividendYield);
        Assert.Equal(205.0m, statistics.TargetPrice);
    }

    [Fact]
    public async Task GetSecurityIdentity_MapsSearchPayloadToTheCanonicalIdentity()
    {
        var http = new StubProviderHttpClient().Enqueue(SearchPayload);
        var connector = CreateConnector(http);

        var response = await connector.GetSecurityIdentityAsync(
            new SecurityLookup("AAPL"),
            CancellationToken.None);
        var outcome = new YahooPayloadReader().Read(response);

        Assert.Equal(ProviderDatasets.YahooTickerProfile, response.Dataset);
        var identity = Assert.IsType<PIQ.Domain.Models.SecurityIdentity>(outcome.Identity);
        Assert.Equal("AAPL", identity.Symbol);
        Assert.Equal("Apple Inc.", identity.CompanyName);
        Assert.Equal("NASDAQ", identity.Exchange);
        Assert.Equal("Technology", identity.Sector);
        Assert.False(string.IsNullOrWhiteSpace(identity.AssetType));
    }

    [Fact]
    public void Read_RejectsUnknownDatasetsByName()
    {
        var response = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = "not-a-dataset",
            Payload = "{}",
            Provenance = TestProvenance.Create("yahoo"),
        };

        var exception = Assert.Throws<ProviderPayloadException>(() => new YahooPayloadReader().Read(response));

        Assert.Contains("no reader", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheQuoteCarriesTheCrumbYahooNowRequires()
    {
        // fc.yahoo.com answers 404 but sets the cookie the crumb is bound to; the transport raises on that 404, so the
        // connector catches it and asks getcrumb for the token (WI-0208).
        var http = new StubProviderHttpClient()
            .Throw(new ProviderTransportException("consent", "yahoo", "https://fc.yahoo.com", HttpStatusCode.NotFound))
            .Enqueue("crumb-1")
            .Enqueue("""{ "quoteResponse": { "result": [ { "symbol": "TEST" } ] } }""");

        var connector = CreateConnector(http);
        await connector.GetMarketStatisticsAsync(new SecurityLookup("TEST"));

        Assert.Equal(3, http.RequestedUris.Count);
        Assert.Equal("https://fc.yahoo.com", http.RequestedUris[0]);
        Assert.EndsWith("/v1/test/getcrumb", http.RequestedUris[1], StringComparison.Ordinal);
        Assert.Contains("crumb=crumb-1", http.RequestedUris[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARefusedCrumbIsRefreshedOnceAndTheQuoteRetried()
    {
        var http = new StubProviderHttpClient()
            .Throw(new ProviderTransportException("consent", "yahoo", "https://fc.yahoo.com", HttpStatusCode.NotFound))
            .Enqueue("crumb-1")
            .Throw(new ProviderTransportException("refused", "yahoo", "quote", HttpStatusCode.Unauthorized))
            .Throw(new ProviderTransportException("consent", "yahoo", "https://fc.yahoo.com", HttpStatusCode.NotFound))
            .Enqueue("crumb-2")
            .Enqueue("""{ "quoteResponse": { "result": [ { "symbol": "TEST" } ] } }""");

        var connector = CreateConnector(http);
        await connector.GetMarketStatisticsAsync(new SecurityLookup("TEST"));

        Assert.Contains("crumb=crumb-1", http.RequestedUris[2], StringComparison.Ordinal);
        Assert.Contains("crumb=crumb-2", http.RequestedUris[5], StringComparison.Ordinal);
    }

    private static YahooConnector CreateConnector(StubProviderHttpClient http) =>
        new(TestConnectorOptions.Create(), http, new FixedTimeProvider());

    [Fact]
    public void ReadDailyBars_CarriesTheDividendFromTheEventBucket()
    {
        var response = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooDailyBars,
            Payload = ChartPayload,
            Symbol = "AAPL",
            Provenance = TestProvenance.Create("yahoo"),
        };

        var outcome = new YahooPayloadReader().Read(response);

        // WAVE-5.2 (WI-0301): a dividend the chart names rides the session it was paid on.
        var paid = Assert.Single(outcome.TradeBars, bar => bar.TradingDate == new DateTime(2023, 11, 16));
        Assert.Equal(0.24m, paid.Dividend);
        Assert.Equal(0m, Assert.Single(outcome.TradeBars, bar => bar.TradingDate == new DateTime(2023, 11, 15)).Dividend);
    }

    [Fact]
    public void ReadOptionChain_MapsCallsAndPutsToCanonicalContracts()
    {
        const string payload = """
            {
              "optionChain": {
                "result": [
                  {
                    "underlyingSymbol": "AAPL",
                    "expirationDates": [ 1767225600 ],
                    "strikes": [ 200 ],
                    "options": [
                      {
                        "expirationDate": 1767225600,
                        "calls": [
                          { "contractSymbol": "AAPL260101C00200000", "strike": 200, "bid": 5.1, "ask": 5.3,
                            "lastPrice": 5.2, "volume": 1200, "openInterest": 8000,
                            "impliedVolatility": 0.25, "expiration": 1767225600 }
                        ],
                        "puts": [
                          { "contractSymbol": "AAPL260101P00200000", "strike": 200, "bid": 4.1, "ask": 4.3,
                            "lastPrice": 4.2, "volume": 900, "openInterest": 7000,
                            "impliedVolatility": 0.3, "expiration": 1767225600 }
                        ]
                      }
                    ]
                  }
                ],
                "error": null
              }
            }
            """;

        var response = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooOptionChain,
            Payload = payload,
            Symbol = "AAPL",
            Provenance = TestProvenance.Create("yahoo"),
        };

        var outcome = new YahooPayloadReader().Read(response);

        Assert.Equal(2, outcome.OptionContracts.Count);

        var call = Assert.Single(outcome.OptionContracts, contract => contract.OptionType == "Call");
        Assert.Equal("AAPL260101C00200000", call.ContractId);
        Assert.Equal(200m, call.Strike);
        Assert.Equal(new DateTime(2026, 1, 1), call.ExpirationDate);
        Assert.Equal(5.1m, call.Bid);
        Assert.Equal(5.3m, call.Ask);
        Assert.Equal(5.2m, call.LastPrice);
        Assert.Equal(1200, call.Volume);
        Assert.Equal(8000, call.OpenInterest);
        Assert.Equal(0.25m, call.ImpliedVolatility);

        var put = Assert.Single(outcome.OptionContracts, contract => contract.OptionType == "Put");
        Assert.Equal(900, put.Volume);
        Assert.Equal(0.3m, put.ImpliedVolatility);

        Assert.Empty(outcome.Warnings);
        Assert.Equal(ContentArtifactCategory.ProviderPayload, Assert.IsType<RawPayloadArtifact>(outcome.RawPayload).Category);
    }

    [Fact]
    public async Task GetOptionChain_RequestsTheOptionsEndpointWithTheExpiryAndNamesItsDataset()
    {
        const string payload = """{ "optionChain": { "result": [], "error": null } }""";
        var http = new StubProviderHttpClient().Enqueue(payload);
        var connector = CreateConnector(http);

        var response = await connector.GetOptionChainAsync(
            new OptionChainRequest(new SecurityLookup("AAPL"), new DateOnly(2026, 1, 1)),
            CancellationToken.None);

        Assert.Equal(ProviderDatasets.YahooOptionChain, response.Dataset);
        Assert.Contains("/v7/finance/options/AAPL", http.RequestedUris[0], StringComparison.Ordinal);
        Assert.Contains("date=", http.RequestedUris[0], StringComparison.Ordinal);
    }
}