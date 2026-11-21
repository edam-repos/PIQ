using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Search;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves WI-0080 against the real stores: the metadata the ingestion writes into PostgreSQL <c>jsonb</c> is readable
/// over HTTP, filtered by opportunity, event class and a containment predicate the index serves, with the payload
/// arriving as JSON rather than as an escaped string.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EventMetadataQueryTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static readonly DateOnly ObservationDate = new(2026, 3, 16);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production ingestion, persistence and search wiring.</param>
    public EventMetadataQueryTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task IngestedEventMetadata_IsReadableAndFilterableOverHttp()
    {
        var seriesId = "PIQTEST" + Guid.NewGuid().ToString("N")[..14];
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestMacroObservationAsync(_factory, opportunityId, seriesId, ObservationDate, "4.33");

            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var byOpportunity = await analyst.GetFromJsonAsync<List<EventMetadataModel>>(
                $"/api/events/metadata?opportunityId={opportunityId}&take=50",
                Options);

            Assert.NotNull(byOpportunity);
            var row = Assert.Single(byOpportunity!);

            Assert.Equal(opportunityId, row.OpportunityId);
            Assert.Equal("IndustryEvent", row.EventType);
            Assert.True(row.PayloadParsed);

            // The payload travels as JSON, so a client reads the recorded facts rather than parsing an escaped string.
            Assert.Equal(JsonValueKind.Object, row.Payload.ValueKind);
            Assert.Equal("IndustryEvent", row.Payload.GetProperty("eventClass").GetString());
            Assert.False(string.IsNullOrWhiteSpace(row.Payload.GetProperty("fingerprint").GetString()));

            // The class filter and the containment filter answer the same row, through different predicates: the first
            // is a column comparison, the second is the GIN-indexed `@>` containment. Both are combined with the
            // opportunity so the claim is about the predicates rather than about which tied timestamp reached the first
            // page — ordering among identical `EventTimestamp` values has no tie-breaker yet (WI-0093).
            var byClass = await analyst.GetFromJsonAsync<List<EventMetadataModel>>(
                $"/api/events/metadata?opportunityId={opportunityId}&eventType=IndustryEvent&take=50",
                Options);

            Assert.NotNull(byClass);
            Assert.Contains(byClass!, candidate => candidate.Id == row.Id);

            var byContainment = await analyst.GetFromJsonAsync<List<EventMetadataModel>>(
                $"/api/events/metadata?opportunityId={opportunityId}&contains=" + Uri.EscapeDataString("{\"eventClass\":\"IndustryEvent\"}") + "&take=50",
                Options);

            Assert.NotNull(byContainment);
            Assert.Contains(byContainment!, candidate => candidate.Id == row.Id);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AContainmentFilterThatIsNotAJsonObject_IsTheCallersMistake()
    {
        using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var refused = await analyst.GetAsync("/api/events/metadata?contains=not-json");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        var unauthenticated = await _factory.CreateClient().GetAsync("/api/events/metadata");
        Assert.Contains(
            unauthenticated.StatusCode,
            new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
