using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.4</c> (<c>WI-0247</c>) against the real system of record: the Gordon value over the dividends the record
/// holds, the liquidation floor over its balance sheet and the analyst's two authored deductions, and a non-payer answered as
/// an absence rather than a zero.
/// </summary>
/// <remarks>
/// The seeded ticker carries four quarters of 0.50 per share (a trailing 2.00), assets 5 000, liabilities 3 000 and ten
/// derived shares, and the set authors 100 of preferred equity and 400 of intangibles. At a 3% dividend growth and a 10%
/// discount rate the value is 2.06 ÷ 0.07 = <b>29.4286</b>; the floor is (5 000 − 3 000 − 100 − 400) ÷ 10 = <b>150</b>.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class DividendAndFloorInputTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public DividendAndFloorInputTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheDividendValueAndTheFloorComputeOnTheRecordedTicker()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, dividendPerShare: 0.5m);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            Assert.Equal(201, (await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test")).StatusCode);

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            Assert.NotNull(read);
            Assert.Null(read!.Absence);

            var dividend = DividendDiscountCalculator.Compute(read.Inputs!);
            var scenario = Assert.Single(dividend.Scenarios, value => value.Kind == ValuationScenarioKind.Base);

            Assert.True(scenario.IsAssessable, scenario.Absence);
            Assert.Equal(2m, dividend.TrailingDividend);
            Assert.Equal(2.06m, scenario.NextDividend);
            Assert.Equal(29.4286m, scenario.PerShareValue);

            var floor = AssetFloorCalculator.Compute(read.Inputs!);

            Assert.True(floor.IsAssessable, floor.Absence);
            Assert.Equal(5_000m, floor.TotalAssets);
            Assert.Equal(3_000m, floor.TotalLiabilities);
            Assert.Equal(100m, floor.PreferredEquity);
            Assert.Equal(400m, floor.Intangibles);
            Assert.Equal(1_500m, floor.NetTangibleAssets);
            Assert.Equal(150m, floor.PerShareValue);
            Assert.Contains("Liquidation floor", floor.Label, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ANonPayerIsAnAbsenceOnTheRealRecord()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, dividendPerShare: null);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test");

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            var dividend = DividendDiscountCalculator.Compute(read!.Inputs!);

            Assert.All(dividend.Scenarios, value =>
            {
                Assert.False(value.IsAssessable);
                Assert.Null(value.PerShareValue);
            });

            // The floor does not depend on a dividend, so it is still computed — the two methods fail independently.
            Assert.True(AssetFloorCalculator.Compute(read.Inputs!).IsAssessable);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<Guid> SeedAsync(string symbol, decimal? dividendPerShare)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

        await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, "Sector-" + Guid.NewGuid().ToString("N")[..8]);

        // The seed's third argument is a gross-margin percentage; net income is set on the period itself.
        var quarters = new[]
        {
            CanonicalSeed.Period(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 9, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
        };

        foreach (var period in quarters)
        {
            period.NetIncome = 100m;
            period.OperatingIncome = 120m;
            period.DepreciationAndAmortization = 20m;
            period.TotalAssets = 5_000m;
            period.TotalLiabilities = 3_000m;
            period.TotalDebt = 900m;
            period.CashAndEquivalents = 300m;
            period.DividendsPerShare = dividendPerShare;
        }

        await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, quarters);

        return opportunityId;
    }

    private static ValuationAssumptionDraft Draft() =>
        new(
            HorizonYears: 3,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 100m,
            Intangibles: 400m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                new("Bear", 0.25m, 0.02m, 0.09m, 14m, 0.01m),
                new("Base", 0.50m, 0.08m, 0.10m, 22.5m, 0.03m),
                new("Bull", 0.25m, 0.15m, 0.11m, 30m, 0.05m),
            ],
            Peers: [],
            Reason: "The dividend-value and liquidation-floor proof.");
}

