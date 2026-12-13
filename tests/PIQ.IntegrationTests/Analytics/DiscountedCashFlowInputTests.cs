using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.4</c> (<c>WI-0245</c>, <c>DEC-181</c>) against the real system of record: the assembler reads a ticker's
/// recorded statements and its authored set, the discounted cash flow computes the same numbers a hand-computed example
/// gives, and an opportunity with no authored set — or no opportunity at all — is a named absence rather than a figure.
/// </summary>
/// <remarks>
/// The seed's four quarters carry revenue 200, net income 100, earnings per share 10 and free cash flow 50 each, so the
/// trailing-twelve-month figures are 800, 400, 40 and 200 with a derived share count of ten. Authored at growth 8%, discount
/// rate 10%, a three-year horizon and terminal growth 2.5%, that is exactly the example the unit suite pins by hand.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class DiscountedCashFlowInputTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public DiscountedCashFlowInputTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheDcfComputesOnTheRecordedTickerAndTheAuthoredSet()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            var authored = await assumptions.AuthorAsync(opportunityId, Draft("The hosted-record proof."), "integration-test");

            Assert.True(authored.StatusCode == 201, authored.Problem);

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            Assert.NotNull(read);
            Assert.Null(read!.Absence);
            Assert.Equal(symbol, read.Symbol);

            var inputs = read.Inputs!;
            Assert.Equal(200m, inputs.Aggregates.FreeCashFlow);
            Assert.Equal(10m, inputs.Aggregates.SharesOutstanding);
            Assert.Equal(3, inputs.HorizonYears);
            Assert.Equal(0.025m, inputs.TerminalGrowthRate);
            Assert.Equal(1, inputs.AssumptionSetVersion);
            Assert.Equal(3, inputs.Scenarios.Count);

            var model = DiscountedCashFlowCalculator.Compute(inputs);
            var scenario = Assert.Single(model.Scenarios, value => value.Kind == ValuationScenarioKind.Base);

            // The same numbers the unit suite checks by hand: 200 × 1.08³ discounted at 10% plus its terminal value.
            Assert.True(scenario.IsAssessable, scenario.Absence);
            Assert.Equal(251.9424m, scenario.FinalYearCashFlow);
            Assert.Equal(578.4451m, scenario.PresentValueOfForecast);
            Assert.Equal(3443.2128m, scenario.TerminalValue);
            Assert.Equal(2586.9367m, scenario.PresentValueOfTerminal);
            Assert.Equal(3165.3818m, scenario.EnterpriseValue);
            Assert.Equal(316.5382m, scenario.PerShareValue);

            var sensitivity = scenario.Sensitivity;
            Assert.NotNull(sensitivity);
            Assert.Equal(9, sensitivity!.AssessableCells);
            Assert.Equal(15.5278m, sensitivity.ChangeAtLowerDiscountPercent);
            Assert.Equal(-11.8716m, sensitivity.ChangeAtHigherDiscountPercent);
            Assert.Equal(6.2647m, sensitivity.ChangeAtHigherTerminalPercent);
            Assert.Equal(-5.4816m, sensitivity.ChangeAtLowerTerminalPercent);

            Assert.Contains("version 1", model.Basis, StringComparison.Ordinal);
            Assert.Contains("four consecutive quarters", model.Basis, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASecondVersionIsTheOneTheMethodsRead()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            await assumptions.AuthorAsync(opportunityId, Draft("The first statement."), "integration-test");

            var restated = Draft("Restated: a higher discount rate.") with
            {
                Scenarios =
                [
                    Scenario(ValuationScenarioKind.Bear, 0.25m, 0.02m, 0.09m),
                    Scenario(ValuationScenarioKind.Base, 0.50m, 0.08m, 0.12m),
                    Scenario(ValuationScenarioKind.Bull, 0.25m, 0.15m, 0.13m),
                ],
            };

            var second = await assumptions.AuthorAsync(opportunityId, restated, "integration-test");
            Assert.Equal(201, second.StatusCode);

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            Assert.NotNull(read);
            Assert.Equal(2, read!.Inputs!.AssumptionSetVersion);

            // A higher base discount rate values the same flows lower, and the model names the version it used.
            var model = DiscountedCashFlowCalculator.Compute(read.Inputs);
            var scenario = Assert.Single(model.Scenarios, value => value.Kind == ValuationScenarioKind.Base);

            Assert.True(scenario.PerShareValue < 316.5382m);
            Assert.Contains("version 2", model.Basis, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task NoAuthoredSetIsANamedAbsenceRatherThanAFigure()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol);

            using var scope = _factory.Services.CreateScope();
            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            Assert.NotNull(read);
            Assert.Null(read!.Inputs);
            Assert.Contains("No authored assumption set", read.Absence!, StringComparison.Ordinal);
            Assert.Contains("Thesis.Modify", read.Absence!, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnUnknownOpportunityIsNotARead()
    {
        using var scope = _factory.Services.CreateScope();
        var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();

        Assert.Null(await assembler.GetAsync(Guid.NewGuid()));
    }

    private async Task<Guid> SeedAsync(string symbol)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

        await CanonicalSeed.IngestTickerProfileAsync(
            _factory,
            opportunityId,
            symbol,
            "Sector-" + Guid.NewGuid().ToString("N")[..8]);

        await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, FourQuarters());

        return opportunityId;
    }

    private static FinancialPeriod[] FourQuarters()
    {
        var periods = new[]
        {
            CanonicalSeed.Period(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 9, 30, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
            CanonicalSeed.Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 200m, 50m, 10m, 50m),
        };

        foreach (var period in periods)
        {
            // The aggregate reads net income for the share-count derivation and the balance sheet for the other methods.
            period.NetIncome = 100m;
            period.OperatingIncome = 120m;
            period.TotalAssets = 5_000m;
            period.TotalLiabilities = 3_000m;
            period.TotalDebt = 900m;
            period.CashAndEquivalents = 300m;
            period.DepreciationAndAmortization = 20m;
            period.DividendsPerShare = 0.5m;
        }

        return periods;
    }

    private static ValuationAssumptionDraft Draft(string reason) =>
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
                Scenario(ValuationScenarioKind.Bear, 0.25m, 0.02m, 0.09m),
                Scenario(ValuationScenarioKind.Base, 0.50m, 0.08m, 0.10m),
                Scenario(ValuationScenarioKind.Bull, 0.25m, 0.15m, 0.11m),
            ],
            Peers: [],
            Reason: reason);

    private static ValuationAssumptionScenarioDraft Scenario(
        ValuationScenarioKind kind,
        decimal probability,
        decimal growthRate,
        decimal discountRate) =>
        new(kind.ToString(), probability, growthRate, discountRate, 22.5m, 0.03m);
}

