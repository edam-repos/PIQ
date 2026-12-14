using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.6</c> (<c>WI-0251</c>, <c>DEC-185</c>) against the real system of record: a staged plan is recorded as one
/// immutable row naming the latest recorded assessment and the close it used, a ladder that deploys only 90% is refused naming
/// the sum, a plan naming an assessment that is not the latest is refused with 409, a second plan is a second row, and the
/// stored row says in its own field that the platform places no order.
/// </summary>
/// <remarks>
/// The seeded record is <c>WAVE-4.5</c>'s: four quarters (revenue 800, net income 400, free cash flow 200, dividends 2.00, ten
/// derived shares), a balance sheet of 5 000 assets and 3 000 liabilities, an authored set at a 20% margin, and one session at
/// 400 so the plan's recorded close is a fact. The ladder's prices are computed by the test from the recorded weighted value —
/// 20% / 25% / 30% off it — because the rules refuse a price that is not the value less its discount.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class ValuationExecutionPlanRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static readonly DateTime PeerDate = new(2026, 11, 30);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public ValuationExecutionPlanRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task APlanIsRecordedOnTheRealStoreAndReadBackWithItsInputsAndTheNotAnOrderField()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await CanonicalSeed.IngestBarsAsync(
                _factory, opportunityId, symbol, [400m], new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
            await AuthorAsync(opportunityId);

            using var client = await PmAsync();

            var assessment = await RecordAssessmentAsync(client, opportunityId);
            var weighted = assessment.WeightedValue!.Value;

            var response = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Ladder(assessment.AssessmentId, weighted, "Three rungs at the workbook's discount tiers."));

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, $"{(int)response.StatusCode}: {body}");

            var plan = JsonSerializer.Deserialize<ValuationExecutionPlanModel>(body, Options)!;

            Assert.Equal(opportunityId, plan.OpportunityId);
            Assert.Equal(assessment.AssessmentId, plan.AssessmentId);
            Assert.Equal(assessment.AssumptionSetId, plan.AssumptionSetId);
            Assert.Equal(1, plan.AssumptionSetVersion);
            Assert.Equal(weighted, plan.WeightedValue);
            Assert.Equal(0.20m, plan.MarginOfSafety);
            Assert.Equal(400m, plan.LastClose);
            Assert.NotNull(plan.LastSession);
            Assert.Equal(ValuationPlanShapes.Tranches, plan.Shape);
            Assert.Equal("Development Portfolio Manager", plan.Author);
            Assert.Equal("Three rungs at the workbook's discount tiers.", plan.Rationale);

            // The ladder is arithmetic over the recorded weighted value: 500 → 400 / 375 / 350 at 20% / 25% / 30%, and its
            // allocations sum to the whole intent.
            Assert.Equal(3, plan.Tranches.Count);
            Assert.Equal(100m, plan.Tranches.Sum(rung => rung.AllocationPercent));
            Assert.Equal(
                Math.Round(weighted * 0.8m, 4, MidpointRounding.AwayFromZero),
                plan.Tranches[0].Price);
            Assert.True(plan.Tranches[0].Price > plan.Tranches[1].Price);
            Assert.True(plan.Tranches[1].Price > plan.Tranches[2].Price);

            // No instalment terms on a ladder, and the row states what it is not, as a field.
            Assert.Null(plan.InstalmentAmount);
            Assert.Null(plan.InstalmentCadence);
            Assert.Null(plan.InstalmentCount);
            Assert.Contains("no order", plan.NotAnOrderStatement, StringComparison.Ordinal);
            Assert.Contains("no position", plan.NotAnOrderStatement, StringComparison.Ordinal);
            Assert.Contains("recommends nothing", plan.Note, StringComparison.Ordinal);

            // The read serves the recorded row, not a recomputation.
            var read = await client.GetFromJsonAsync<ValuationExecutionPlanRead>(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Options);

            Assert.NotNull(read);
            Assert.Null(read!.Absence);
            Assert.Equal(symbol, read.Symbol);
            Assert.Equal(plan.PlanId, read.Plan!.PlanId);
            Assert.Equal(plan.WeightedValue, read.Plan.WeightedValue);
            Assert.Equal(400m, read.Plan.LastClose);
            Assert.Equal(3, read.Plan.Tranches.Count);
            Assert.Contains("no order", read.Plan.NotAnOrderStatement, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task APlanThatDeploysNinetyPercentIsRefusedNamingTheSum()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await PmAsync();
            var assessment = await RecordAssessmentAsync(client, opportunityId);

            var payload = new
            {
                assessmentId = assessment.AssessmentId,
                shape = ValuationPlanShapes.Tranches,
                tranches = new[]
                {
                    new { allocationPercent = 33m, price = Price(assessment.WeightedValue!.Value, 20m), discountPercent = 20m },
                    new { allocationPercent = 33m, price = Price(assessment.WeightedValue!.Value, 25m), discountPercent = 25m },
                    new { allocationPercent = 24m, price = Price(assessment.WeightedValue!.Value, 30m), discountPercent = 30m },
                },
                rationale = "A plan that deploys 90% of the intent.",
            };

            var response = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                payload);

            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("tranches", body, StringComparison.Ordinal);
            Assert.Contains("90", body, StringComparison.Ordinal);
            Assert.Contains("100", body, StringComparison.Ordinal);

            // Nothing was recorded.
            var read = await client.GetFromJsonAsync<ValuationExecutionPlanRead>(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Options);

            Assert.Null(read!.Plan);
            Assert.NotNull(read.Absence);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task APlanNamingAnAssessmentThatIsNotTheLatestIsRefusedWithItsReason()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await PmAsync();
            var assessment = await RecordAssessmentAsync(client, opportunityId);
            var unknown = Guid.NewGuid();

            var response = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Ladder(unknown, assessment.WeightedValue!.Value, "Built from an assessment nobody recorded."));

            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains(unknown.ToString(), body, StringComparison.Ordinal);
            Assert.Contains("not the latest", body, StringComparison.Ordinal);

            // An opportunity with no assessment at all is refused with that fact, not given a plan over nothing.
            var other = CanonicalSeed.NewSymbol();

            try
            {
                var otherId = await SeedAsync(other, withStatements: false);
                var noAssessment = await client.PostAsJsonAsync(
                    $"/api/opportunities/{otherId}/valuation/plan",
                    Ladder(unknown, 500m, "No assessment is recorded."));

                var noAssessmentBody = await noAssessment.Content.ReadAsStringAsync();

                Assert.Equal(HttpStatusCode.Conflict, noAssessment.StatusCode);
                Assert.Contains("No assessment is recorded", noAssessmentBody, StringComparison.Ordinal);
            }
            finally
            {
                await CanonicalSeed.DeleteAsync(_factory, other);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASecondPlanIsASecondRowAndTheReadServesTheLatest()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await PmAsync();
            var assessment = await RecordAssessmentAsync(client, opportunityId);

            var first = await RecordPlanAsync(client, opportunityId, assessment, "The first ladder.");
            var second = await RecordPlanAsync(client, opportunityId, assessment, "The same value, re-thought.");

            Assert.NotEqual(first.PlanId, second.PlanId);

            var read = await client.GetFromJsonAsync<ValuationExecutionPlanRead>(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Options);

            Assert.Equal(second.PlanId, read!.Plan!.PlanId);
            Assert.Equal("The same value, re-thought.", read.Plan.Rationale);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            Assert.Equal(2, await db.ValuationExecutionPlans
                .AsNoTracking()
                .Where(plan => plan.OpportunityId == opportunityId)
                .CountAsync());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ThePlanRoutesAreGuardedAndTheAbsenceIsNamed()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, withStatements: true);
            await AuthorAsync(opportunityId);

            using var client = await PmAsync();
            var assessment = await RecordAssessmentAsync(client, opportunityId);

            // The write is Thesis.Modify: the analyst holds Analytics.Execute, not this.
            using var analyst = await AnalystAsync();
            var refused = await analyst.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Ladder(assessment.AssessmentId, assessment.WeightedValue!.Value, "The analyst may not author a plan."));

            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

            // The read is Opportunity.Read, so the analyst may read the absence.
            var read = await analyst.GetFromJsonAsync<ValuationExecutionPlanRead>(
                $"/api/opportunities/{opportunityId}/valuation/plan",
                Options);

            Assert.NotNull(read);
            Assert.Null(read!.Plan);
            Assert.Contains("No staged plan is recorded", read.Absence!, StringComparison.Ordinal);

            // No credential, no route.
            using var anonymous = _factory.CreateClient();

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                (await anonymous.GetAsync($"/api/opportunities/{opportunityId}/valuation/plan")).StatusCode);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                (await anonymous.PostAsJsonAsync(
                    $"/api/opportunities/{opportunityId}/valuation/plan",
                    Ladder(assessment.AssessmentId, assessment.WeightedValue!.Value, "No credential."))).StatusCode);

            // An unknown opportunity is a 404 on both routes, not an empty answer.
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/valuation/plan")).StatusCode);

            Assert.Equal(
                HttpStatusCode.NotFound,
                (await client.PostAsJsonAsync(
                    $"/api/opportunities/{Guid.NewGuid()}/valuation/plan",
                    Ladder(assessment.AssessmentId, 500m, "Unknown ticker."))).StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static object Ladder(Guid assessmentId, decimal weightedValue, string rationale) =>
        new
        {
            assessmentId,
            shape = ValuationPlanShapes.Tranches,
            tranches = new[]
            {
                new { allocationPercent = 33m, price = Price(weightedValue, 20m), discountPercent = 20m },
                new { allocationPercent = 33m, price = Price(weightedValue, 25m), discountPercent = 25m },
                new { allocationPercent = 34m, price = Price(weightedValue, 30m), discountPercent = 30m },
            },
            rationale,
        };

    /// <summary>The recorded weighted value less a discount, to the precision a price is served at.</summary>
    private static decimal Price(decimal weightedValue, decimal discountPercent) =>
        Math.Round(weightedValue * (1m - (discountPercent / 100m)), 4, MidpointRounding.AwayFromZero);

    private static async Task<ValuationAssessmentModel> RecordAssessmentAsync(HttpClient client, Guid opportunityId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/valuation/assessment",
            new { rationale = "The spectrum this plan is built from." });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"{(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<ValuationAssessmentModel>(body, Options)!;
    }

    private static async Task<ValuationExecutionPlanModel> RecordPlanAsync(
        HttpClient client,
        Guid opportunityId,
        ValuationAssessmentModel assessment,
        string rationale)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/valuation/plan",
            Ladder(assessment.AssessmentId, assessment.WeightedValue!.Value, rationale));

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"{(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<ValuationExecutionPlanModel>(body, Options)!;
    }

    private async Task<Guid> SeedAsync(string symbol, bool withStatements)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
        await CanonicalSeed.IngestTickerProfileAsync(
            _factory,
            opportunityId,
            symbol,
            "Sector-" + Guid.NewGuid().ToString("N")[..8],
            "Application Software");

        if (withStatements)
        {
            await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters(2025));
        }

        return opportunityId;
    }

    private async Task<Guid> AuthorAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
        var store = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var authored = await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test");

        Assert.True(authored.StatusCode == 201, authored.Problem);

        return await store.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
            .Select(set => set.AssumptionSetId)
            .SingleAsync();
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
                Scenario("Bear", 0.25m, 0.02m, 0.09m),
                Scenario("Base", 0.50m, 0.08m, 0.10m),
                Scenario("Bull", 0.25m, 0.15m, 0.11m),
            ],
            Peers:
            [
                Peer("YUM", 18m, "Company filings, FY2026", "Franchise mix differs."),
                Peer("QSR", 22.5m, "Company filings, FY2026", "Smaller international footprint."),
                Peer("WING", 31.25m, "Company filings, FY2026", "Wingstop has higher growth."),
            ],
            Reason: "The integration suite's authored set, with the peers the cohort is taken over.");

    private static ValuationAssumptionScenarioDraft Scenario(
        string kind,
        decimal probability,
        decimal growth,
        decimal discount) =>
        new(kind, probability, growth, discount, 22.5m, 0.02m);

    private static ValuationAssumptionPeerDraft Peer(string symbol, decimal multiple, string source, string caveat) =>
        new(symbol, "P/E", multiple, source, PeerDate, caveat);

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

    private Task<HttpClient> PmAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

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
