using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.MarketData;
using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WAVE-5.2</c> (<c>WI-0297</c>, <c>DEC-189</c>): the bulk history plan states its request count without calling a
/// provider, a run over its ceiling is refused before the first request, and an admitted run writes a seeded payload through the
/// single ingestion path — never a live provider in a test.
/// </summary>
[Trait("Category", "Integration")]
public sealed class BulkHistoryRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public BulkHistoryRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ThePlanStatesItsCostWithoutCallingAProvider()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await AnalystAsync();

            var plan = await client.GetFromJsonAsync<BulkHistoryPlanRead>(
                "/api/market-data/bulk-history/plan?years=3",
                Options);

            Assert.NotNull(plan);
            Assert.Equal(3, plan!.Plan.Years);
            Assert.True(plan.Plan.Tickers >= 1);
            Assert.Equal(plan.Plan.Windows.Count, plan.Plan.Requests);
            Assert.Contains("request(s)", plan.Summary, StringComparison.Ordinal);

            // Every window ends no later than today, and the current year's windows end today.
            Assert.All(plan.Plan.Windows, window => Assert.True(window.To <= Today));
            Assert.All(
                plan.Plan.Windows.Where(window => window.Year == Today.Year),
                window => Assert.Equal(Today, window.To));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheRunIsRefusedWhenThePlanExceedsItsCeiling()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await PmAsync();

            var response = await client.PostAsync(
                "/api/market-data/bulk-history?years=10&maximumRequests=1",
                content: null);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("request(s)", body, StringComparison.Ordinal);
            Assert.Contains("may make 1", body, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheRunWritesASeededPayloadThroughTheIngestionPath()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var service = new BulkHistoryService(
                scope.ServiceProvider.GetRequiredService<IOpportunityQueryService>(),
                scope.ServiceProvider.GetRequiredService<IConnectorProviderRegistry>(),
                scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>(),
                TimeProvider.System);

            var result = await service.RunAsync(
                years: 1,
                maximumRequests: BulkHistoryPlanner.DefaultMaximumRequests,
                fetch: (window, _) => window.Symbol == symbol
                    ? Task.FromResult(Payload(window.Symbol))
                    : throw new InvalidOperationException("This suite seeds one ticker; every other window is a failure it asserts."));

            Assert.Equal(200, result.StatusCode);
            Assert.NotNull(result.Report);

            var report = result.Report!;
            Assert.Equal(1, report.Succeeded);
            Assert.Equal(report.Requests - 1, report.Failed);

            var seeded = Assert.Single(report.Windows, window => window.Symbol == symbol);
            Assert.Equal("written", seeded.Outcome);
            Assert.True(seeded.Inserted >= 2);
            Assert.Null(seeded.Problem);

            // The bars are the payload's own sessions, recorded through the ingestion path.
            using var client = await AnalystAsync();
            var series = await client.GetFromJsonAsync<BarSeries>(
                $"/api/opportunities/{opportunityId}/bars?take=400",
                Options);

            Assert.NotNull(series);
            Assert.Contains(series!.Bars, bar => bar.TradingDate == new DateTime(2025, 1, 2) && bar.Close == 300m);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private sealed record BarSeries(IReadOnlyList<Bar> Bars);

    private sealed record Bar(DateTime TradingDate, decimal Close);

    private static ProviderResponse Payload(string symbol)
    {
        var timestamps = string.Join(
            ", ",
            new DateTimeOffset(2025, 1, 2, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(),
            new DateTimeOffset(2025, 1, 3, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds());

        return new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooDailyBars,
            Symbol = symbol,
            Payload = $$"""
                {
                  "chart": {
                    "result": [
                      {
                        "meta": { "symbol": "{{symbol}}" },
                        "timestamp": [ {{timestamps}} ],
                        "indicators": {
                          "quote": [
                            {
                              "open": [ 300.0, 310.0 ],
                              "high": [ 301.0, 311.0 ],
                              "low": [ 299.0, 309.0 ],
                              "close": [ 300.0, 310.0 ],
                              "volume": [ 1000000, 1200000 ]
                            }
                          ],
                          "adjclose": [ { "adjclose": [ 300.0, 310.0 ] } ]
                        }
                      }
                    ],
                    "error": null
                  }
                }
                """,
            Provenance = new ProviderProvenance(
                "yahoo",
                "chart-v8-eod",
                "yahoo-public-terms-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };
    }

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
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }
}
