using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.11</c> (<c>WI-0262</c>, <c>DEC-035</c>) against the real system of record: the board returns one row per
/// tracked ticker in one payload, a valued ticker carries the two derived cells the workbook states, a ticker without an
/// assessment carries its named absence rather than a zero, and the route is guarded.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ValuationBoardRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static readonly DateTime PeerDate = new(2026, 11, 30);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public ValuationBoardRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheBoardServesOneRowPerTrackedTickerWithTheDerivedCells()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, "Sector-" + Guid.NewGuid().ToString("N")[..8]);
            await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters(2025));
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [400m], new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

            await AuthorAsync(opportunityId);

            using var analyst = await AnalystAsync();

            var recorded = await analyst.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assessment",
                new { rationale = "The board's row." });
            Assert.Equal(HttpStatusCode.Created, recorded.StatusCode);

            var board = await analyst.GetFromJsonAsync<ValuationBoardRead>("/api/valuation/board", Options);

            Assert.NotNull(board);
            Assert.Contains("recommends nothing", board!.Note, StringComparison.Ordinal);

            var row = Assert.Single(board.Rows, candidate => candidate.Symbol == symbol);

            // The reference close and the valued block are the recorded numbers.
            Assert.Equal(400m, row.ReferenceClose.Value);
            Assert.NotNull(row.WeightedValue.Value);
            Assert.Equal(0.20m, row.MarginOfSafety.Value);

            // The two derived cells are the workbook's arithmetic, stated as such and computed on the platform.
            var expectedMaximum = Math.Round(row.WeightedValue.Value!.Value * 0.8m, 4, MidpointRounding.AwayFromZero);
            Assert.Equal(expectedMaximum, row.MaximumEntry.Value);
            Assert.Equal(
                Math.Round((expectedMaximum / 400m * 100m) - 100m, 4, MidpointRounding.AwayFromZero),
                row.RequiredPriceChange.Value);

            // The technical context is served beside it, and the pattern state is one of the detector's own names.
            Assert.Contains(row.Technical.PatternState, new[] { "CupForming", "HandleForming", "PivotCleared", "NotAPattern" });
            Assert.Null(row.Absence);
            Assert.Null(row.Review);

            // WAVE-4.12 (WI-0264): the same assessment exports the same six sections, byte for byte.
            var export = await analyst.GetAsync($"/api/opportunities/{opportunityId}/valuation/export");
            var csv = await export.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, export.StatusCode);
            Assert.Equal("text/csv", export.Content.Headers.ContentType?.MediaType);
            Assert.StartsWith("Section,Item,Value,Unit,Source,AsOf", csv, StringComparison.Ordinal);

            foreach (var section in new[] { "Summary", "Inputs", "Peers", "Scenarios", "Calculations", "Sources" })
            {
                Assert.Contains(section + ",", csv, StringComparison.Ordinal);
            }

            Assert.Equal(
                csv,
                await analyst.GetStringAsync($"/api/opportunities/{opportunityId}/valuation/export"));

            // A ticker the board holds no assessment for carries its absence, not a zero.
            var unvalued = CanonicalSeed.NewSymbol();

            try
            {
                var unvaluedId = await CanonicalSeed.CreateOpportunityAsync(_factory, unvalued);
                await CanonicalSeed.IngestTickerProfileAsync(_factory, unvaluedId, unvalued, "Sector-" + Guid.NewGuid().ToString("N")[..8]);

                var withAbsence = await analyst.GetFromJsonAsync<ValuationBoardRead>("/api/valuation/board", Options);
                var absentRow = Assert.Single(withAbsence!.Rows, candidate => candidate.Symbol == unvalued);

                Assert.False(absentRow.WeightedValue.IsPresent);
                Assert.Contains("No assessment is recorded", absentRow.Absence!, StringComparison.Ordinal);
                Assert.False(absentRow.MaximumEntry.IsPresent);

                // An assessment is what a workbook is built from: without one the export refuses and names the absence.
                var refused = await analyst.GetAsync($"/api/opportunities/{unvaluedId}/valuation/export");
                var refusal = await refused.Content.ReadAsStringAsync();

                Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
                Assert.Contains("No assessment is recorded", refusal, StringComparison.Ordinal);
            }
            finally
            {
                await CanonicalSeed.DeleteAsync(_factory, unvalued);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheBoardIsGuarded()
    {
        using var anonymous = _factory.CreateClient();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/valuation/board")).StatusCode);
    }

    private async Task<Guid> AuthorAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();

        var authored = await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test");
        Assert.True(authored.StatusCode == 201, authored.Problem);

        return opportunityId;
    }

    private static ValuationAssumptionDraft Draft() =>
        new(
            HorizonYears: 3,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                new("Bear", 0.25m, 0.02m, 0.09m, 22.5m, 0.02m),
                new("Base", 0.50m, 0.08m, 0.10m, 22.5m, 0.02m),
                new("Bull", 0.25m, 0.15m, 0.11m, 22.5m, 0.02m),
            ],
            Peers:
            [
                new("YUM", "P/E", 18m, "Company filings, FY2026", PeerDate, "Franchise mix differs."),
                new("QSR", "P/E", 22.5m, "Company filings, FY2026", PeerDate, "Smaller international footprint."),
                new("WING", "P/E", 31.25m, "Company filings, FY2026", PeerDate, "Wingstop has higher growth."),
            ],
            Reason: "The board suite's authored set, with the peers the cohort is taken over.");

    private static FinancialPeriod[] FourQuarters(int year) =>
    [
        WithFacts(CanonicalSeed.Period(new DateTime(year, 3, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 6, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 9, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithFacts(CanonicalSeed.Period(new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
    ];

    private static FinancialPeriod WithFacts(FinancialPeriod period)
    {
        period.NetIncome = 100m;
        period.OperatingIncome = 120m;
        period.TotalAssets = 5_000m;
        period.TotalLiabilities = 3_000m;
        period.TotalDebt = 900m;
        period.CashAndEquivalents = 300m;
        period.DepreciationAndAmortization = 20m;
        period.DividendsPerShare = 0.5m;

        return period;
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
