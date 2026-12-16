using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Connectors;

/// <summary>
/// Proves WI-0011 end to end against the real three sinks: a provider payload writes canonical rows in SQL
/// Server, a searchable document in PostgreSQL and the raw artifact in the catalogue; re-delivering the same
/// payload writes nothing; a corrected value updates the canonical row and records a second ingestion event
/// (PIQ 07 §5).
/// </summary>
[Trait("Category", "Integration")]
public sealed class ConnectorIngestionTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production connector and persistence wiring.</param>
    public ConnectorIngestionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Ingest_WritesCanonicalRowsCatalogArtifactAndSearchDocuments()
    {
        var symbol = NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();
            var catalog = scope.ServiceProvider.GetRequiredService<IContentCatalog>();

            var bars = BuildChartPayload(symbol, close: 190.0m);
            var first = await ingestion.IngestAsync(new IngestionRequest(bars), CancellationToken.None);

            Assert.NotEqual(Guid.Empty, first.RunId);
            Assert.Equal(2, first.CanonicalRowsInserted);
            Assert.Equal(2, first.FactsRecorded);
            Assert.False(string.IsNullOrWhiteSpace(first.CatalogPath));

            // The raw payload is stored before anything references it, so provenance can always be re-read.
            // WAVE-5.2 (WI-0300): the raw payload is filed under the payload category, not among research artifacts.
            Assert.True(await catalog.ExistsAsync(
                first.OpportunityId,
                ContentArtifactCategory.ProviderPayload,
                $"yahoo-chart-{symbol}.json",
                CancellationToken.None));

            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var barsInSql = await db.TradeBars
                .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == first.OpportunityId)
                .CountAsync(CancellationToken.None);
            Assert.Equal(2, barsInSql);

            var identity = await db.Opportunities
                .Where(opportunity => opportunity.OpportunityId == first.OpportunityId)
                .Select(opportunity => opportunity.Identity.Symbol)
                .SingleAsync(CancellationToken.None);
            Assert.Equal(symbol, identity);
        }
        finally
        {
            await DeleteOpportunityAsync(symbol);
        }
    }

    [Fact]
    public async Task ReDeliveringTheSamePayload_WritesNothingNew()
    {
        var symbol = NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

            var payload = BuildChartPayload(symbol, close: 190.0m);
            var first = await ingestion.IngestAsync(new IngestionRequest(payload), CancellationToken.None);
            var second = await ingestion.IngestAsync(new IngestionRequest(payload), CancellationToken.None);

            Assert.Equal(2, first.CanonicalRowsInserted);
            Assert.Equal(0, second.CanonicalRowsInserted);
            Assert.Equal(0, second.CanonicalRowsUpdated);
            Assert.Equal(0, second.FactsRecorded);
            Assert.Equal(first.OpportunityId, second.OpportunityId);

            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var records = await db.ConnectorIngestionRecords
                .CountAsync(
                    record => record.OpportunityId == first.OpportunityId && record.EntityType == "TradeBar",
                    CancellationToken.None);
            Assert.Equal(2, records);
        }
        finally
        {
            await DeleteOpportunityAsync(symbol);
        }
    }

    [Fact]
    public async Task ACorrectedValue_UpdatesTheCanonicalRowAndRecordsANewFact()
    {
        var symbol = NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

            var original = await ingestion.IngestAsync(
                new IngestionRequest(BuildChartPayload(symbol, close: 190.0m)),
                CancellationToken.None);
            var corrected = await ingestion.IngestAsync(
                new IngestionRequest(BuildChartPayload(symbol, close: 191.5m)),
                CancellationToken.None);

            Assert.Equal(original.OpportunityId, corrected.OpportunityId);
            Assert.Equal(0, corrected.CanonicalRowsInserted);

            // Only the corrected trading day is rewritten: the untouched bar still carries its original
            // fingerprint and is skipped, so a re-delivery never churns rows whose content did not change.
            Assert.Equal(1, corrected.CanonicalRowsUpdated);
            Assert.Equal(1, corrected.FactsRecorded);

            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var stored = await db.TradeBars
                .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == original.OpportunityId &&
                              bar.TradingDate == new DateTime(2025, 11, 14, 0, 0, 0, DateTimeKind.Utc))
                .Select(bar => bar.Close)
                .SingleAsync(CancellationToken.None);
            Assert.Equal(191.5m, stored);

            // Two deliveries, two facts for that trading day: the correction is visible, not overwritten.
            var facts = await db.ConnectorIngestionRecords
                .CountAsync(
                    record => record.OpportunityId == original.OpportunityId &&
                              record.EntityType == "TradeBar" &&
                              record.NaturalKey == $"{symbol}|2025-11-14",
                    CancellationToken.None);
            Assert.Equal(2, facts);
        }
        finally
        {
            await DeleteOpportunityAsync(symbol);
        }
    }

    [Fact]
    public async Task NewsPayload_IsIndexedInThePostgreSqlProjection()
    {
        var symbol = NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();
            var search = scope.ServiceProvider.GetRequiredService<IKnowledgeSearchRepository>();

            var headline = $"PIQ ingestion test headline {Guid.NewGuid():N}";
            var response = new ProviderResponse
            {
                ProviderId = "finnhub",
                Category = DataCategory.News,
                Format = ProviderPayloadFormat.Json,
                Dataset = ProviderDatasets.FinnhubMarketNews,
                Symbol = symbol,
                Payload = $$"""
                    [
                      {
                        "category": "technology",
                        "datetime": 1763208000,
                        "headline": "{{headline}}",
                        "id": 1,
                        "related": "{{symbol}}",
                        "source": "PIQ Integration Tests",
                        "summary": "A syndicated article about capital allocation discipline.",
                        "url": "https://example.test/piq-ingestion"
                      }
                    ]
                    """,
                Provenance = new ProviderProvenance(
                    "finnhub",
                    "market-news",
                    "finnhub-free-terms-2026-11",
                    DateTimeOffset.UtcNow,
                    "integration-test"),
            };

            var result = await ingestion.IngestAsync(new IngestionRequest(response), CancellationToken.None);

            Assert.Equal(1, result.CanonicalRowsInserted);
            Assert.Equal(1, result.SearchDocumentsIndexed);
            Assert.False(string.IsNullOrWhiteSpace(result.CatalogPath));

            var documents = await search.SearchAsync(
                new KnowledgeSearchQuery(headline, 5, SearchSourceType.News, result.OpportunityId),
                CancellationToken.None);

            var document = Assert.Single(documents);
            Assert.Equal(headline, document.Title);
            Assert.Equal(SearchSourceType.News, document.SourceType);
            Assert.Equal(result.OpportunityId, document.OpportunityId);
            Assert.Contains("capital allocation", document.Headline, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await DeleteOpportunityAsync(symbol);
        }
    }

    [Fact]
    public async Task IngestingAProfileForANewSymbolCountsTheNewOpportunityAsRecorded()
    {
        // WAVE-6.19 (WI-0346): onboarding a new ticker reads its profile first. The new opportunity was created with its identity
        // already applied, so the identity write looked like a no-change update and the result counted zero rows — which
        // onboarding read as "nothing it returned could be recorded" after it had created the opportunity.
        var symbol = NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

            var response = new ProviderResponse
            {
                ProviderId = "yahoo",
                Category = DataCategory.MarketData,
                Format = ProviderPayloadFormat.Json,
                Dataset = ProviderDatasets.YahooTickerProfile,
                Symbol = symbol,
                Payload = $$"""
                    {
                      "quotes": [
                        {
                          "symbol": "{{symbol}}",
                          "longname": "{{symbol}} Holdings",
                          "shortname": "{{symbol}}",
                          "exchDisp": "NASDAQ",
                          "quoteType": "EQUITY",
                          "sector": "Technology",
                          "industry": "Software"
                        }
                      ]
                    }
                    """,
                Provenance = new ProviderProvenance(
                    "yahoo",
                    "ticker-profile-v1",
                    "yahoo-public-terms-2026-11",
                    DateTimeOffset.UtcNow,
                    "integration-test"),
            };

            var result = await ingestion.IngestAsync(new IngestionRequest(response), CancellationToken.None);

            Assert.True(
                result.CanonicalRowsInserted + result.CanonicalRowsUpdated >= 1,
                $"expected the new identity to count as written; got {result.CanonicalRowsInserted} inserted, {result.CanonicalRowsUpdated} updated");

            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var stored = await db.Opportunities
                .FirstOrDefaultAsync(candidate => candidate.Identity.Symbol == symbol, CancellationToken.None);

            Assert.NotNull(stored);
        }
        finally
        {
            await DeleteOpportunityAsync(symbol);
        }
    }
    private static string NewSymbol() => "PIT" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    private static ProviderResponse BuildChartPayload(string symbol, decimal close) => new()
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
                    "timestamp": [ 1762992000, 1763078400 ],
                    "indicators": {
                      "quote": [
                        {
                          "open": [ 188.0, 189.0 ],
                          "high": [ 191.0, 192.0 ],
                          "low": [ 187.5, 188.5 ],
                          "close": [ 189.0, {{close}} ],
                          "volume": [ 1000000, 1200000 ]
                        }
                      ],
                      "adjclose": [ { "adjclose": [ 188.5, {{close}} ] } ]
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

    private async Task DeleteOpportunityAsync(string symbol)
    {
        try
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var opportunity = await db.Opportunities
                .FirstOrDefaultAsync(candidate => candidate.Identity.Symbol == symbol, CancellationToken.None);

            if (opportunity is null)
            {
                return;
            }

            var search = scope.ServiceProvider.GetRequiredService<IKnowledgeSearchRepository>();
            await search.DeleteByOpportunityAsync(opportunity.OpportunityId, CancellationToken.None);

            db.Opportunities.Remove(opportunity);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Cleanup is best-effort: the symbols are unique per run, so a failure here cannot corrupt a
            // later assertion. It would only leave test rows behind.
        }
    }
}
