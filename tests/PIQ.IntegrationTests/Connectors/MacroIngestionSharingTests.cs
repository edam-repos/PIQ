using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Connectors;

/// <summary>
/// Proves WI-0079: a macro observation ingested for two opportunities is recorded for both. The canonical row is owned
/// by one opportunity while the observation belongs to every company exposed to it, so the identity of the record has
/// to name its owner — otherwise the first opportunity's fingerprint suppresses the second opportunity's row, and the
/// platform reports a complete ingestion while writing nothing.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MacroIngestionSharingTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly DateOnly ObservationDate = new(2026, 3, 16);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production ingestion and persistence wiring.</param>
    public MacroIngestionSharingTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheSameMacroObservation_IsRecordedForEveryOpportunityThatIngestsIt()
    {
        // A series identifier unique to this run, so the suite cannot collide with a real FRED series or with a
        // concurrent test: the defect under test is about two *opportunities*, not two runs.
        var seriesId = "PIQTEST" + Guid.NewGuid().ToString("N")[..14];

        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var firstOpportunity = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var secondOpportunity = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            var firstIngestion = await CanonicalSeed.IngestMacroObservationAsync(
                _factory,
                firstOpportunity,
                seriesId,
                ObservationDate,
                "4.33");

            var secondIngestion = await CanonicalSeed.IngestMacroObservationAsync(
                _factory,
                secondOpportunity,
                seriesId,
                ObservationDate,
                "4.33");

            // The second ingestion is not a replay: it has its own record, and it inserted a row.
            Assert.NotEqual(firstIngestion.RunId, secondIngestion.RunId);
            Assert.Equal(1, secondIngestion.CanonicalRowsInserted);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            var firstEvents = await db.Opportunities
                .AsNoTracking()
                .Where(candidate => candidate.OpportunityId == firstOpportunity)
                .SelectMany(candidate => candidate.IndustryProfile.IndustryEvents)
                .ToListAsync(CancellationToken.None);

            var secondEvents = await db.Opportunities
                .AsNoTracking()
                .Where(candidate => candidate.OpportunityId == secondOpportunity)
                .SelectMany(candidate => candidate.IndustryProfile.IndustryEvents)
                .ToListAsync(CancellationToken.None);

            // Both opportunities see the same observation, in their own timeline.
            Assert.Single(firstEvents);
            Assert.Single(secondEvents);
            Assert.Equal(ObservationDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), secondEvents[0].EventDate);
            Assert.Equal(firstEvents[0].Title, secondEvents[0].Title);
            Assert.Equal(firstEvents[0].Summary, secondEvents[0].Summary);

            // One ingestion record per opportunity: the second one exists at all only because its identity names its
            // owner, and the fingerprint column is unique across the database.
            var recorded = await db.ConnectorIngestionRecords
                .AsNoTracking()
                .CountAsync(
                    record => record.RunId == firstIngestion.RunId || record.RunId == secondIngestion.RunId,
                    CancellationToken.None);

            Assert.Equal(2, recorded);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    [Fact]
    public async Task ReplayingTheSameObservation_ForTheSameOpportunity_WritesNothingTwice()
    {
        var seriesId = "PIQTEST" + Guid.NewGuid().ToString("N")[..14];

        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            var first = await CanonicalSeed.IngestMacroObservationAsync(
                _factory,
                opportunityId,
                seriesId,
                ObservationDate,
                "4.33");

            var replay = await CanonicalSeed.IngestMacroObservationAsync(
                _factory,
                opportunityId,
                seriesId,
                ObservationDate,
                "4.33");

            // Scoping the identity to the owner must not turn the deduplication off: the same evidence for the same
            // opportunity is still a replay.
            Assert.Equal(0, replay.CanonicalRowsInserted);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            var events = await db.Opportunities
                .AsNoTracking()
                .Where(candidate => candidate.OpportunityId == opportunityId)
                .SelectMany(candidate => candidate.IndustryProfile.IndustryEvents)
                .CountAsync(CancellationToken.None);

            Assert.Equal(1, events);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }
}
