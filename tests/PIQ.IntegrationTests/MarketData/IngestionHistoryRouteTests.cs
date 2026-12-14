using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.Application.MarketData;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WAVE-5.2</c> (<c>WI-0299</c>) against the real system of record: an ingestion records what it wrote to both stores, the
/// reconciliation read serves the run's counts and the projection's current count, and the route is guarded.
/// </summary>
[Trait("Category", "Integration")]
public sealed class IngestionHistoryRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public IngestionHistoryRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheReadServesTheRunsCountsAndTheProjectsCurrentCount()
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

            using var client = await AnalystAsync();

            var read = await client.GetFromJsonAsync<IngestionHistoryRead>(
                $"/api/connectors/ingestion-runs/{opportunityId}",
                Options);

            Assert.NotNull(read);
            Assert.Equal(opportunityId, read!.OpportunityId);
            Assert.Contains("rebuildable", read.Note, StringComparison.Ordinal);

            // Bars carry no search documents, so the projection is legitimately empty and the run says so rather than failing.
            Assert.Equal(0, read.ProjectedDocuments);
            Assert.NotEmpty(read.Runs);

            var run = read.Runs[0];
            Assert.True(run.RowsWritten > 0);
            Assert.Equal(0, run.DocumentsWritten);
            Assert.Equal("Succeeded", run.Outcome);
            Assert.Null(run.Detail);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheRouteIsGuardedAndAnUnknownOpportunityIsNotFound()
    {
        using var analyst = await AnalystAsync();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await analyst.GetAsync($"/api/connectors/ingestion-runs/{Guid.NewGuid()}")).StatusCode);

        using var anonymous = _factory.CreateClient();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/connectors/ingestion-runs/{Guid.NewGuid()}")).StatusCode);
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }
}
