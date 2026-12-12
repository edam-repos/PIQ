using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.1</c> against the real system of record: the valuation input read answers with the recorded
/// aggregates and a verdict per method, the peer cohort is taken over the recorded sector and never includes the subject,
/// a peer with no statements is listed and excluded rather than counted as zero, and both routes are guarded like every
/// other opportunity-scoped read.
/// </summary>
/// <remarks>
/// The statements and bars arrive through the platform's own ingestion and seed helpers, so the suite reads what the
/// record actually holds. Cohorts are asserted over a sector unique to each test, because the integration store is
/// shared between suites and a fixed sector would make the peer count depend on test order.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class ValuationRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public ValuationRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheInputReadServesTheRecordedAggregatesAndAVerdictPerMethod()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var sector = UniqueSector();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, sector, "Application Software");
            await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters(2025));

            using var client = await AnalystAsync();

            var model = await client.GetFromJsonAsync<ValuationInputsModel>(
                $"/api/opportunities/{opportunityId}/valuation/inputs",
                Options);

            Assert.NotNull(model);
            Assert.Equal(opportunityId, model!.OpportunityId);
            Assert.Equal(symbol, model.Symbol);
            Assert.Equal(sector, model.Sector);

            // Four consecutive quarters, summed: 4 × 200 revenue, 4 × 100 net income, 4 × 10 EPS, 4 × 50 free cash flow.
            Assert.Equal("four consecutive quarters", model.Basis);
            Assert.Null(model.Absence);
            Assert.Equal(4, model.PeriodsRead);
            Assert.Equal(4, model.QuarterlyPeriods);

            var revenue = Input(model, "Revenue (trailing twelve months)");
            Assert.Equal(800m, revenue.Value);
            Assert.Equal("recorded", revenue.Status);

            var shares = Input(model, "Shares outstanding (derived)");
            Assert.Equal(10m, shares.Value);
            Assert.Equal("derived", shares.Status);

            var close = Input(model, "Last recorded close");
            Assert.Equal(190m, close.Value);

            // No dividend is recorded for a symbol the seed never paid one to, and that is an absence, not a zero.
            var dividend = Input(model, "Dividends per share (trailing twelve months)");
            Assert.Null(dividend.Value);
            Assert.Equal("absent", dividend.Status);
            Assert.NotNull(dividend.Absence);

            // The balance-sheet inputs have no column to read yet, and each says so rather than reporting zero.
            var assets = Input(model, "Total assets");
            Assert.Equal("absent", assets.Status);
            Assert.Contains("balance sheet is not ingested", assets.Absence);

            Assert.Equal(13, model.Inputs.Count);
            Assert.Equal(4, model.Methods.Count);

            var dcf = model.Methods.Single(method => method.Method == "DiscountedCashFlow");
            Assert.True(dcf.IsAssessable);

            var ddm = model.Methods.Single(method => method.Method == "DividendDiscount");
            Assert.False(ddm.IsAssessable);
            Assert.Contains("No dividend is recorded", ddm.Reason);

            var assetBased = model.Methods.Single(method => method.Method == "AssetBased");
            Assert.False(assetBased.IsAssessable);
            Assert.Contains("total assets", assetBased.Reason);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheCohortIsTakenOverTheRecordedSectorAndExcludesTheSubjectAndTheFixture()
    {
        var sector = UniqueSector();
        var subject = CanonicalSeed.NewSymbol();
        var peers = new[] { CanonicalSeed.NewSymbol(), CanonicalSeed.NewSymbol(), CanonicalSeed.NewSymbol() };
        var bare = CanonicalSeed.NewSymbol();

        try
        {
            var subjectId = await SeedAsync(subject, sector, withStatements: true);
            var peerIds = new List<Guid>(peers.Length);

            foreach (var peer in peers)
            {
                peerIds.Add(await SeedAsync(peer, sector, withStatements: true));
            }

            // A peer in the same sector with no statements at all: it must be listed, and excluded from the counts.
            await SeedAsync(bare, sector, withStatements: false);

            using var client = await AnalystAsync();

            var model = await client.GetFromJsonAsync<ValuationCohortModel>(
                $"/api/opportunities/{subjectId}/valuation/cohort",
                Options);

            Assert.NotNull(model);
            Assert.Equal(subject, model!.Symbol);
            Assert.Equal(sector, model.Sector);
            Assert.Contains(sector, model.Basis);

            // The subject is never its own peer.
            Assert.DoesNotContain(model.Rows, row => row.Symbol == subject);

            // Three peers with statements and one without: the bare peer is a row, not a silent omission.
            Assert.Equal(4, model.Rows.Count);
            Assert.Contains(model.Rows, row => row.Symbol == bare && row.Pe is null && row.Note is not null);

            // 190 ÷ 40 TTM EPS, and (190 × 10 shares) ÷ 800 TTM revenue, on every measured peer.
            Assert.True(model.Pe.IsAssessable);
            Assert.Equal(3, model.Pe.Count);
            Assert.Equal(1, model.Pe.Excluded);
            Assert.Equal(4.75m, model.Pe.Median);

            Assert.True(model.Ps.IsAssessable);
            Assert.Equal(2.375m, model.Ps.Median);

            // A five-ticker record cannot always reach three peers inside one sector, so the caller may name the cohort.
            // The same three peers give the same medians, and the basis says who named them.
            var named = await client.GetFromJsonAsync<ValuationCohortModel>(
                $"/api/opportunities/{subjectId}/valuation/cohort?peers={string.Join(',', peerIds)}",
                Options);

            Assert.NotNull(named);
            Assert.Contains("named by the caller", named!.Basis);
            Assert.True(named.Pe.IsAssessable);
            Assert.Equal(4.75m, named.Pe.Median);
            Assert.Equal(3, named.Pe.Count);
            Assert.Equal(3, named.Rows.Count);

            // A malformed cohort is refused by the platform's one cohort rule, not silently ignored.
            var malformed = await client.GetAsync(
                $"/api/opportunities/{subjectId}/valuation/cohort?peers=not-an-identifier");

            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        }
        finally
        {
            foreach (var symbol in peers.Append(subject).Append(bare))
            {
                await CanonicalSeed.DeleteAsync(_factory, symbol);
            }
        }
    }

    [Fact]
    public async Task AnUnknownOpportunityAnswers404OnBothRoutes()
    {
        using var client = await AnalystAsync();
        var unknown = Guid.NewGuid();

        var inputs = await client.GetAsync($"/api/opportunities/{unknown}/valuation/inputs");
        var cohort = await client.GetAsync($"/api/opportunities/{unknown}/valuation/cohort");

        Assert.Equal(HttpStatusCode.NotFound, inputs.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, cohort.StatusCode);
    }

    [Fact]
    public async Task BothRoutesAreGuardedLikeEveryOtherOpportunityRead()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var inputs = await anonymous.GetAsync($"/api/opportunities/{opportunityId}/valuation/inputs");
            var cohort = await anonymous.GetAsync($"/api/opportunities/{opportunityId}/valuation/cohort");

            Assert.Equal(HttpStatusCode.Unauthorized, inputs.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, cohort.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheBarsReadNowServesTheRecordedDividend()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            // A bar series long enough for the read to reach back a year, with the dividend on the middle session.
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                [100m, 101m, 102m],
                firstSession: new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));

            using var client = await AnalystAsync();

            var series = await client.GetFromJsonAsync<OpportunityBarSeriesModel>(
                $"/api/opportunities/{opportunityId}/bars?take=5",
                Options);

            Assert.NotNull(series);

            // The field exists on the wire and carries the recorded column; the seed records no dividend, so it is zero
            // rather than absent — a recorded bar is a fact about a session whatever it paid.
            Assert.All(series!.Bars, bar => Assert.Equal(0m, bar.Dividend));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<Guid> SeedAsync(string symbol, string sector, bool withStatements)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
        await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, sector, "Application Software");

        if (withStatements)
        {
            await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters(2025));
        }

        return opportunityId;
    }

    private static FinancialPeriod[] FourQuarters(int year) =>
    [
        WithNetIncome(CanonicalSeed.Period(new DateTime(year, 3, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithNetIncome(CanonicalSeed.Period(new DateTime(year, 6, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithNetIncome(CanonicalSeed.Period(new DateTime(year, 9, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
        WithNetIncome(CanonicalSeed.Period(new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m)),
    ];

    private static FinancialPeriod WithNetIncome(FinancialPeriod period)
    {
        // The seed's builder carries revenue, EPS and free cash flow; the share-count derivation needs net income too.
        period.NetIncome = 100m;
        return period;
    }

    private static ValuationInputModel Input(ValuationInputsModel model, string name) =>
        model.Inputs.Single(input => input.Name == name);

    private static string UniqueSector() => "Sector-" + Guid.NewGuid().ToString("N")[..8];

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
