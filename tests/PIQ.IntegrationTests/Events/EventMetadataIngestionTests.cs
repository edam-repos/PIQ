using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.Infrastructure.Search;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves the wave requirement that ingested corporate and industry/macroeconomic events also land in the
/// PostgreSQL <c>jsonb</c> metadata store (PIQ 02, docs/project-specifications.md §4.2), through the platform's
/// single write path and with an identity derived from the ingestion fingerprint — so a replay updates the row it
/// already wrote instead of appending a second one (DEC-026, DEC-033).
/// </summary>
[Trait("Category", "Integration")]
public sealed class EventMetadataIngestionTests : IClassFixture<PiqWebApplicationFactory>
{
    /// <summary>
    /// The title the SEC reader composes for a filing. <c>WAVE-3.49</c> (<c>WI-0230</c>, <c>DEC-166</c>) replaced the
    /// mechanical "10-K filed 2025-10-31" with the form's meaning, and moved the filing date out of the title into
    /// <c>eventDate</c> and the event timestamp, where a reader joins on it. The expectation here predated that change;
    /// <c>WAVE-4.1</c> corrected it (the assertion, not the reader) and recorded the correction.
    /// </summary>
    private const string FilingTitle = "10-K — Annual report";

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production ingestion, persistence and PostgreSQL wiring.</param>
    public EventMetadataIngestionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task CorporateEvent_IsProjectedIntoTheJsonbMetadataStore()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var opportunityId = Guid.Empty;

        try
        {
            opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var accession = $"0000320193-25-{Guid.NewGuid():N}"[..20];

            var result = await IngestFilingAsync(_factory, opportunityId, symbol, accession);
            Assert.Equal(1, result.CanonicalRowsInserted);
            Assert.Equal(opportunityId, result.OpportunityId);

            var rows = await LoadMetadataAsync(_factory, opportunityId);
            var row = Assert.Single(rows);

            Assert.Equal("CorporateEvent", row.EventType);
            Assert.Equal(opportunityId, row.OpportunityId);
            Assert.Equal("sec-edgar", row.Source);
            Assert.Equal(new DateTime(2025, 10, 31, 0, 0, 0, DateTimeKind.Utc), row.EventTimestamp);
            Assert.NotNull(row.CreatedAt);

            // The payload is a JSON object naming the event and carrying the identity a reader joins back on.
            using var document = JsonDocument.Parse(row.PayloadJson);
            var payload = document.RootElement;
            Assert.Equal(JsonValueKind.Object, payload.ValueKind);
            Assert.Equal("CorporateEvent", payload.GetProperty("eventClass").GetString());
            Assert.Equal("Filing", payload.GetProperty("eventType").GetString());
            Assert.Equal(FilingTitle, payload.GetProperty("title").GetString());
            Assert.Equal("Unclassified", payload.GetProperty("impactClassification").GetString());
            Assert.Equal("2025-10-31", payload.GetProperty("eventDate").GetString());
            Assert.Equal(symbol, payload.GetProperty("symbol").GetString());
            Assert.Equal(opportunityId.ToString(), payload.GetProperty("opportunityId").GetString());
            Assert.Equal("sec-edgar", payload.GetProperty("providerId").GetString());
            Assert.Equal(ProviderDatasets.SecFilingsIndex, payload.GetProperty("dataset").GetString());
            Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("naturalKey").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("fingerprint").GetString()));

            // The canonical event records three measured impacts; they travel with the payload.
            var impacts = payload.GetProperty("impacts");
            Assert.Equal(0m, impacts.GetProperty("confidence").GetDecimal());
            Assert.Equal(0m, impacts.GetProperty("risk").GetDecimal());
            Assert.Equal(0m, impacts.GetProperty("expectation").GetDecimal());

            // The reader path the HTTP layer would use sees the row without any extra work.
            using var scope = _factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IEventMetadataRepository>();

            var byType = await repository.FindAsync(
                new EventMetadataQuery("{}", "CorporateEvent", opportunityId),
                CancellationToken.None);
            Assert.Equal(row.Id, Assert.Single(byType).Id);

            var byTitle = await repository.FindAsync(
                new EventMetadataQuery($$"""{"title":"{{FilingTitle}}"}""", OpportunityId: opportunityId),
                CancellationToken.None);
            Assert.Equal(row.Id, Assert.Single(byTitle).Id);
        }
        finally
        {
            await DeleteMetadataAsync(_factory, opportunityId);
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ReIngestingTheSamePayload_LeavesOneMetadataRow()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var opportunityId = Guid.Empty;

        try
        {
            opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var accession = $"0000320193-25-{Guid.NewGuid():N}"[..20];

            var first = await IngestFilingAsync(_factory, opportunityId, symbol, accession);
            Assert.Equal(1, first.CanonicalRowsInserted);

            var written = Assert.Single(await LoadMetadataAsync(_factory, opportunityId));

            // The same payload, byte for byte, delivered a second time.
            var second = await IngestFilingAsync(_factory, opportunityId, symbol, accession);
            Assert.Equal(0, second.CanonicalRowsInserted);
            Assert.Equal(0, second.FactsRecorded);

            var replayed = Assert.Single(await LoadMetadataAsync(_factory, opportunityId));

            // One row, not two: the identity is the fact's ingestion fingerprint, so the replay updated the row
            // the first delivery wrote rather than inserting a duplicate beside it.
            Assert.Equal(written.Id, replayed.Id);
            Assert.Equal(written.PayloadJson, replayed.PayloadJson);
            Assert.Equal(written.EventTimestamp, replayed.EventTimestamp);
        }
        finally
        {
            await DeleteMetadataAsync(_factory, opportunityId);
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task CorporateAndIndustryEvents_BothLand_WithDistinctEventClasses()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var opportunityId = Guid.Empty;

        try
        {
            opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var accession = $"0000320193-25-{Guid.NewGuid():N}"[..20];

            await IngestFilingAsync(_factory, opportunityId, symbol, accession);

            // A FRED observation is macro context, which the reader records as an IndustryEvent. The series id is
            // unique per run because a macro fact's natural key is the series and observation date, not the
            // opportunity: a fixed series/date is one global fact, and a second opportunity ingesting it records
            // nothing (recorded as a PROPOSED discovery, not papered over here).
            var seriesId = "PIQTEST" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

            var macro = await IngestMacroAsync(_factory, opportunityId, seriesId);
            Assert.Equal(1, macro.CanonicalRowsInserted);

            var rows = await LoadMetadataAsync(_factory, opportunityId);
            Assert.Equal(2, rows.Count);

            var corporate = Assert.Single(rows, entry => entry.EventType == "CorporateEvent");
            var industry = Assert.Single(rows, entry => entry.EventType == "IndustryEvent");

            Assert.Equal(opportunityId, corporate.OpportunityId);
            Assert.Equal(opportunityId, industry.OpportunityId);
            Assert.Equal("sec-edgar", corporate.Source);
            Assert.Equal("fred", industry.Source);
            Assert.NotEqual(corporate.Id, industry.Id);

            using var corporatePayload = JsonDocument.Parse(corporate.PayloadJson);
            Assert.Equal("Filing", corporatePayload.RootElement.GetProperty("eventType").GetString());

            using var industryPayload = JsonDocument.Parse(industry.PayloadJson);
            Assert.Equal("Macroeconomic", industryPayload.RootElement.GetProperty("eventType").GetString());
            Assert.Equal(seriesId, industryPayload.RootElement.GetProperty("symbol").GetString());
            Assert.Contains("observed", industryPayload.RootElement.GetProperty("summary").GetString()!, StringComparison.Ordinal);

            // IndustryEvent records no numeric impact, so the payload says "not measured" instead of inventing zeroes.
            var impacts = industryPayload.RootElement.GetProperty("impacts");
            Assert.Equal(JsonValueKind.Null, impacts.GetProperty("confidence").ValueKind);
        }
        finally
        {
            await DeleteMetadataAsync(_factory, opportunityId);
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static async Task<IngestionResult> IngestFilingAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string symbol,
        string accession)
    {
        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion
            .IngestAsync(new IngestionRequest(FilingPayload(symbol, accession), opportunityId), CancellationToken.None);
    }

    private static async Task<IngestionResult> IngestMacroAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string seriesId)
    {
        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion
            .IngestAsync(new IngestionRequest(MacroPayload(seriesId), opportunityId), CancellationToken.None);
    }

    private static async Task<List<EventMetadataEntry>> LoadMetadataAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PostgreSqlDbContext>();

        return await db.EventMetadata
            .Where(entry => entry.OpportunityId == opportunityId)
            .ToListAsync(CancellationToken.None);
    }

    /// <summary>Best-effort cleanup: the metadata store has no foreign key back to SQL Server.</summary>
    private static async Task DeleteMetadataAsync(PiqWebApplicationFactory factory, Guid opportunityId)
    {
        if (opportunityId == Guid.Empty)
        {
            return;
        }

        try
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PostgreSqlDbContext>();

            await db.EventMetadata
                .Where(entry => entry.OpportunityId == opportunityId)
                .ExecuteDeleteAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Cleanup is best effort: every run uses a fresh opportunity, so a failure here cannot corrupt a later
            // assertion. It would only leave test rows behind.
        }
    }

    /// <summary>
    /// A submissions index with a single 10-K, which the SEC reader turns into a <c>CorporateEvent</c> of
    /// classification <c>Filing</c>.
    /// </summary>
    private static ProviderResponse FilingPayload(string symbol, string accession) => new()
    {
        ProviderId = "sec-edgar",
        Category = DataCategory.Filings,
        Format = ProviderPayloadFormat.Json,
        Dataset = ProviderDatasets.SecFilingsIndex,
        Symbol = symbol,
        Payload = $$"""
            {
              "cik": 320193,
              "name": "{{symbol}}",
              "filings": {
                "recent": {
                  "accessionNumber": [ "{{accession}}" ],
                  "filingDate": [ "2025-10-31" ],
                  "form": [ "10-K" ],
                  "primaryDocument": [ "piq-10k.htm" ],
                  "primaryDocDescription": [ "ANNUAL REPORT" ]
                }
              }
            }
            """,
        Provenance = new ProviderProvenance(
            "sec-edgar",
            "submissions",
            "sec-edgar-public-terms-2026-11",
            DateTimeOffset.UtcNow,
            "integration-test"),
    };

    /// <summary>
    /// One FRED observation, which the FRED reader turns into an <c>IndustryEvent</c> of classification
    /// <c>Macroeconomic</c>.
    /// </summary>
    private static ProviderResponse MacroPayload(string seriesId) => new()
    {
        ProviderId = "fred",
        Category = DataCategory.Macroeconomic,
        Format = ProviderPayloadFormat.Json,
        Dataset = ProviderDatasets.FredObservations,
        Symbol = seriesId,
        Payload = $$"""
            {
              "realtime_start": "2025-09-02",
              "observations": [
                { "date": "2025-09-01", "value": "4.33" }
              ]
            }
            """,
        Provenance = new ProviderProvenance(
            "fred",
            "series-observations",
            "fred-public-terms-2026-11",
            DateTimeOffset.UtcNow,
            "integration-test"),
    };
}
