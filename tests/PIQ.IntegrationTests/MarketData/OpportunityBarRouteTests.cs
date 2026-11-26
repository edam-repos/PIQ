using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WI-0099</c> against the real system of record: the recorded daily bars are reachable over HTTP, the page
/// limit keeps the most recent sessions and reports the total it was taken from, the series is ordered oldest first,
/// an opportunity with no recorded session answers an empty series with a note rather than an error, and the route is
/// guarded like every other opportunity-scoped read.
/// </summary>
/// <remarks>
/// The bars arrive through <see cref="CanonicalSeed.IngestBarsAsync"/>, so the suite reads what the ingestion path
/// actually wrote rather than rows appended to the table.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class OpportunityBarRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public OpportunityBarRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRouteReturnsTheMostRecentSessionsOldestFirstAndReportsTheTotalItHolds()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            // Creating the opportunity ingests the two-bar chart the aggregate needs, so the series starts with them.
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [101m, 102m, 103m, 104m, 105m],
                firstSession: new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/bars?take=3");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var series = JsonSerializer.Deserialize<OpportunityBarSeriesModel>(body, Options);

            Assert.NotNull(series);
            Assert.Equal(opportunityId, series!.OpportunityId);
            Assert.Equal(symbol, series.Symbol);

            // Seven sessions are recorded (two from the aggregate's own chart plus the five ingested above); the page
            // holds the three most recent and says how many it left behind.
            Assert.Equal(7, series.TotalRecordedBars);
            Assert.Equal(3, series.Bars.Count);
            Assert.Null(series.Note);

            // Newest window, oldest first: a chart reads left to right from its oldest drawn session.
            Assert.Equal(new[] { 103m, 104m, 105m }, series.Bars.Select(bar => bar.Close).ToArray());
            Assert.Equal(2025, series.Bars[^1].TradingDate.Year);
            Assert.Equal(12, series.Bars[^1].TradingDate.Month);
            Assert.Equal(5, series.Bars[^1].TradingDate.Day);
            Assert.Equal(1_000_000L, series.Bars[^1].Volume);

            for (var index = 1; index < series.Bars.Count; index++)
            {
                Assert.True(series.Bars[index].TradingDate > series.Bars[index - 1].TradingDate);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASeriesThatFitsInOnePageIsReturnedWholeWithNoNote()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await AnalystAsync();

            var series = await client.GetFromJsonAsync<OpportunityBarSeriesModel>(
                $"/api/opportunities/{opportunityId}/bars?take=250",
                Options);

            Assert.NotNull(series);
            Assert.Equal(2, series!.TotalRecordedBars);
            Assert.Equal(2, series.Bars.Count);
            Assert.Null(series.Note);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnOpportunityWithNoRecordedBarAnswersAnEmptySeriesWithANoteRatherThanAnError()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // An opportunity whose market ingestion has not run: the aggregate exists and no session does. The rows are
            // removed here because the ingestion path always writes the chart that materialises the aggregate.
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
                var recorded = await db.TradeBars
                    .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId)
                    .ToListAsync(CancellationToken.None);

                db.TradeBars.RemoveRange(recorded);
                await db.SaveChangesAsync(CancellationToken.None);
            }

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/bars");
            var series = await response.Content.ReadFromJsonAsync<OpportunityBarSeriesModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(series);
            Assert.Empty(series!.Bars);
            Assert.Equal(0, series.TotalRecordedBars);
            Assert.Equal(OpportunityBarService.NoBarsRecordedNote, series.Note);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnUnknownOpportunityIsReportedAsNotFound()
    {
        using var client = await AnalystAsync();

        var response = await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/bars");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TheRouteRequiresTheOpportunityReadCapability()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var response = await anonymous.GetAsync($"/api/opportunities/{opportunityId}/bars");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheRouteServesThePlatformMovingAverageWithTheHistoryThePageDoesNotShow()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            // Twelve sessions: the aggregate's own two, then ten ingested here at 101…110 from 2025-12-01.
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m],
                firstSession: new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));

            using var client = await AnalystAsync();

            var series = await client.GetFromJsonAsync<OpportunityBarSeriesModel>(
                $"/api/opportunities/{opportunityId}/bars?take=3&window=4",
                Options);

            Assert.NotNull(series);
            Assert.Equal(3, series!.Bars.Count);
            Assert.Equal(new[] { 108m, 109m, 110m }, series.Bars.Select(bar => bar.Close).ToArray());

            var line = Assert.IsType<RecordedMovingAverageModel>(series.MovingAverage);
            Assert.Equal(4, line.Window);
            Assert.Equal("MA-4", line.Label);

            // The window needs three sessions the drawn page does not show, so the read reached back further than the
            // page: six sessions were read for three drawn ones (trap 1, DEC-080).
            Assert.Equal(6, line.SessionsRead);
            Assert.Equal(3, line.ComputablePoints);
            Assert.Null(line.Note);
            Assert.Equal(3, line.Points.Count);

            // The average is the platform's: 105…108, 106…109, 107…110 over the recorded closes.
            Assert.Equal(new[] { 106.5m, 107.5m, 108.5m }, line.Points.Select(point => point.Value).ToArray());

            // Every point sits on its drawn session and carries the window it read, which starts before the page does.
            for (var index = 0; index < series.Bars.Count; index++)
            {
                Assert.Equal(series.Bars[index].TradingDate, line.Points[index].TradingDate);
                Assert.True(line.Points[index].WindowFirstSession < series.Bars[0].TradingDate);
                Assert.True(line.Points[index].WindowLastSession >= line.Points[index].WindowFirstSession);
                Assert.Equal(4, line.Points[index].WindowSessions);
                Assert.Equal(64, line.Points[index].EvidenceFingerprint.Length);
            }

            Assert.Equal(3, line.Points.Select(point => point.EvidenceFingerprint).Distinct().Count());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASeriesShorterThanTheWindowAnswersAStatedAbsenceInsteadOfAZero()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await AnalystAsync();

            var series = await client.GetFromJsonAsync<OpportunityBarSeriesModel>(
                $"/api/opportunities/{opportunityId}/bars",
                Options);

            Assert.NotNull(series);
            Assert.Equal(2, series!.Bars.Count);

            var line = Assert.IsType<RecordedMovingAverageModel>(series.MovingAverage);
            Assert.Equal(50, line.Window);
            Assert.Equal("MA-50", line.Label);
            Assert.Equal(2, line.SessionsRead);
            Assert.Equal(0, line.ComputablePoints);
            Assert.Empty(line.Points);
            Assert.NotNull(line.Note);
            Assert.Contains("MA-50", line.Note, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
