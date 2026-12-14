using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.9</c> (<c>WI-0259</c>, <c>DEC-187</c>) against the real system of record: the route serves the state, the
/// geometry and the projections the detector measured over recorded sessions, names its rule set and the bars it read, answers a
/// series too short to measure with a named absence, and is guarded.
/// </summary>
/// <remarks>
/// The series is ingested through the platform's own chart reader, so every session arrives as a recorded bar. Its shape is the
/// hand-built one: a left rim at <b>100</b>, a rounded bottom at <b>88</b> (depth <b>12</b>), a right rim at <b>100</b>, a handle
/// to <b>94.5</b> and a clearing close at <b>101</b> on the ingestion's flat volume — so the pivot clears and the breakout volume
/// does not confirm, which is exactly the <c>HandleForming</c> state and the condition named.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class CupAndHandleRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public CupAndHandleRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRouteServesTheMeasuredStateAndItsProjections()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                Series(),
                new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/technical/cup-and-handle");
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {body}");

            var read = JsonSerializer.Deserialize<CupAndHandleRead>(body, Options)!;

            Assert.Equal(symbol, read.Symbol);
            Assert.Equal(CupAndHandleDetector.MethodNote, read.Note);

            var detection = read.Detection;
            Assert.Equal(CupAndHandleStates.HandleForming, detection.State);
            Assert.True(detection.IsPattern);
            Assert.Null(detection.Absence);
            Assert.Equal("breakoutVolume", detection.FailedCondition);
            Assert.Equal(120, detection.SessionsRead);
            Assert.Equal("cup-and-handle", detection.RuleSetIdentity);
            Assert.Equal(1, detection.RuleSetVersion);
            Assert.Equal(64, detection.RuleSetFingerprint.Length);
            Assert.Equal(64, detection.BarsFingerprint.Length);
            Assert.Contains(detection.Tolerances, tolerance =>
                tolerance.Name == CupAndHandleRuleSet.BreakoutVolumeRatio && tolerance.Source == "document");

            var geometry = detection.Geometry!;
            Assert.Equal(100m, geometry.RimLeft);
            Assert.Equal(100m, geometry.RimRight);
            Assert.Equal(88m, geometry.Bottom);
            Assert.Equal(12m, geometry.Depth);
            Assert.Equal(90, geometry.CupSessions);
            Assert.Equal(94.5m, geometry.HandleLow);
            Assert.Equal(18, geometry.HandleSessions);
            Assert.False(geometry.PivotCleared);

            // The target is pivot + depth and the stop is the pattern's distance, in band.
            Assert.Equal(112m, detection.Projections!.Target);
            Assert.Equal(112m, geometry.Pivot + geometry.Depth);
            Assert.Equal(0.055m, detection.Projections.StopDistance);
            Assert.True(detection.Projections.StopInBand);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASeriesTooShortToMeasureIsANamedAbsence()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await AnalystAsync();

            var read = await client.GetFromJsonAsync<CupAndHandleRead>(
                $"/api/opportunities/{opportunityId}/technical/cup-and-handle",
                Options);

            Assert.NotNull(read);
            Assert.NotNull(read!.Detection.Absence);
            Assert.Contains("at least 40", read.Detection.Absence!, StringComparison.Ordinal);
            Assert.Null(read.Detection.Geometry);
            Assert.False(read.Detection.IsPattern);
            Assert.Equal(2, read.Detection.SessionsRead);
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
            (await analyst.GetAsync($"/api/opportunities/{Guid.NewGuid()}/technical/cup-and-handle")).StatusCode);

        using var anonymous = _factory.CreateClient();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/opportunities/{Guid.NewGuid()}/technical/cup-and-handle")).StatusCode);
    }

    /// <summary>
    /// One hundred and twenty sessions: a left rim at 100, a rounded bottom at 88, a right rim at 100, a handle to 94.5 and a
    /// clearing close at 101. The ingestion writes each close as the session's open, high, low and close, which is why the shape
    /// is stated in closes.
    /// </summary>
    private static decimal[] Series()
    {
        var closes = Enumerable.Repeat(95.5m, 120).ToArray();

        closes[0] = 85m;
        closes[10] = 100m;

        for (var index = 50; index <= 56; index++)
        {
            closes[index] = 88m + ((index - 50) * 0.3m);
        }

        closes[100] = 100m;

        for (var index = 101; index <= 118; index++)
        {
            closes[index] = 94.5m;
        }

        closes[119] = 101m;

        return closes;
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
