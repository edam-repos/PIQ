using System.Net.Http.Json;
using System.Text.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WAVE-5.2</c> (<c>WI-0298</c>, <c>DEC-190</c>) against the real system of record: a recorded session carries the
/// snapshot's price **with its session**, a newer session moves it, and an older backfill does not move it backwards.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MarketSnapshotRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public MarketSnapshotRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARecordedSessionCarriesTheSnapshotPriceAndItsDateForwardOnly()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // A later session arrives: the snapshot carries its close and its date.
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [400m],
                new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

            var moved = await ReadMarketAsync(opportunityId);

            Assert.NotNull(moved);
            Assert.Equal(400m, moved!.Price);
            Assert.Equal(new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero), moved.QuotedAt);

            // An older backfill re-delivers an earlier year: the price does not move backwards.
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [300m],
                new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));

            var held = await ReadMarketAsync(opportunityId);

            Assert.NotNull(held);
            Assert.Equal(400m, held!.Price);
            Assert.Equal(new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero), held.QuotedAt);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<MarketSnapshot?> ReadMarketAsync(Guid opportunityId)
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var envelope = await client.GetFromJsonAsync<OpportunityEnvelope>(
            $"/api/opportunities/{opportunityId}",
            Options);

        return envelope?.Market;
    }

    private sealed record OpportunityEnvelope(MarketSnapshot? Market);

    private sealed record MarketSnapshot(decimal? Price, DateTimeOffset? QuotedAt);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }
}
