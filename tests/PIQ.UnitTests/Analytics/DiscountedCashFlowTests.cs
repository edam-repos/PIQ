using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.4</c> (<c>WI-0245</c>, <c>DEC-181</c>): PIQ 09 §3.1's discounted cash flow against a hand-computed example,
/// the nine-cell sensitivity grid the document says must accompany a point output, the absences that replace a value rather
/// than inflating it, and the rounding that happens once at the boundary.
/// </summary>
/// <remarks>
/// The example is deliberately small enough to check by hand: free cash flow 200, growth 8%, discount rate 10%, a three-year
/// horizon, terminal growth 2.5% and ten shares. 200 × 1.08³ = 251.9424; its present values sum to 578.4451; the terminal
/// value is 251.9424 × 1.025 / 0.075 = 3443.2128, worth 2586.9367 today; the enterprise value is 3165.3818 and the per-share
/// value 316.5382.
/// </remarks>
public sealed class DiscountedCashFlowTests
{
    [Fact]
    public void TheDiscountedCashFlowMatchesAHandComputedExample()
    {
        var model = DiscountedCashFlowCalculator.Compute(Example());

        var scenario = Assert.Single(model.Scenarios);

        Assert.Equal(ValuationMethods.DiscountedCashFlow, model.Method);
        Assert.Equal(ValuationScenarioKind.Base, scenario.Kind);
        Assert.True(scenario.IsAssessable);
        Assert.Null(scenario.Absence);

        Assert.Equal(251.9424m, scenario.FinalYearCashFlow);
        Assert.Equal(578.4451m, scenario.PresentValueOfForecast);
        Assert.Equal(3443.2128m, scenario.TerminalValue);
        Assert.Equal(2586.9367m, scenario.PresentValueOfTerminal);
        Assert.Equal(3165.3818m, scenario.EnterpriseValue);
        Assert.Equal(316.5382m, scenario.PerShareValue);

        // The two present values are the enterprise value, rounded: nothing was rounded before them.
        Assert.Equal(
            scenario.EnterpriseValue,
            Math.Round(scenario.PresentValueOfForecast!.Value + scenario.PresentValueOfTerminal!.Value, 4, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void TheGridHoldsNineCellsAndTheBaseCellIsTheReportedValue()
    {
        var scenario = Assert.Single(DiscountedCashFlowCalculator.Compute(Example()).Scenarios);
        var sensitivity = scenario.Sensitivity;

        Assert.NotNull(sensitivity);
        Assert.Equal(DiscountedCashFlowCalculator.GridCellCount, sensitivity!.Cells.Count);
        Assert.Equal(9, sensitivity.AssessableCells);

        var baseCell = Assert.Single(sensitivity.Cells, cell => cell.IsBaseCell);
        Assert.Equal(0, baseCell.DiscountDeltaBasisPoints);
        Assert.Equal(0, baseCell.TerminalGrowthDeltaBasisPoints);
        Assert.Equal(scenario.PerShareValue, baseCell.PerShareValue);
        Assert.Equal(scenario.PerShareValue, sensitivity.BasePerShareValue);
        Assert.Equal(0m, baseCell.ChangePercent);

        // The grid is the discount rate ±100 basis points against the terminal growth rate ±50: the discount rate is the
        // outer loop, so each column of three shares one discount rate.
        Assert.Equal((-100, -50), (sensitivity.Cells[0].DiscountDeltaBasisPoints, sensitivity.Cells[0].TerminalGrowthDeltaBasisPoints));
        Assert.Equal((-100, 0), (sensitivity.Cells[1].DiscountDeltaBasisPoints, sensitivity.Cells[1].TerminalGrowthDeltaBasisPoints));
        Assert.Equal((0, -50), (sensitivity.Cells[3].DiscountDeltaBasisPoints, sensitivity.Cells[3].TerminalGrowthDeltaBasisPoints));
        Assert.Equal((100, 50), (sensitivity.Cells[8].DiscountDeltaBasisPoints, sensitivity.Cells[8].TerminalGrowthDeltaBasisPoints));

        // A higher discount rate values the same flows lower, and a higher terminal growth values them higher.
        Assert.True(sensitivity.Cells[0].PerShareValue > scenario.PerShareValue);
        Assert.True(sensitivity.Cells[8].PerShareValue < scenario.PerShareValue);
    }

    [Fact]
    public void TheDocumentsSpreadClaimIsMeasuredAndTheFourSingleMovesAreReported()
    {
        var sensitivity = Assert.Single(DiscountedCashFlowCalculator.Compute(Example()).Scenarios).Sensitivity!;

        // The document claims ±1% on the discount rate or ±0.5% on terminal growth moves the value "by 20% to 30%". These are
        // the measured numbers for this input set — the four single-input moves, not a combined one.
        Assert.Equal(15.5278m, sensitivity.ChangeAtLowerDiscountPercent);
        Assert.Equal(-11.8716m, sensitivity.ChangeAtHigherDiscountPercent);
        Assert.Equal(6.2647m, sensitivity.ChangeAtHigherTerminalPercent);
        Assert.Equal(-5.4816m, sensitivity.ChangeAtLowerTerminalPercent);

        // The extremes are the cells that move both inputs at once, so they sit outside the single moves.
        Assert.True(sensitivity.MinimumChangePercent < sensitivity.ChangeAtHigherDiscountPercent);
        Assert.True(sensitivity.MaximumChangePercent > sensitivity.ChangeAtLowerDiscountPercent);

        // The answer says what it measured and never restates the document's claim as a fact of the platform's.
        Assert.Contains("20% to 30%", sensitivity.Note, StringComparison.Ordinal);
        Assert.Contains("measured", sensitivity.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ACellWhoseDiscountRateFallsToTheTerminalGrowthIsAnAbsenceWithItsReason()
    {
        // A 3% discount rate against 2.5% terminal growth is assessable; its −100 bp column is not (2.0% ≤ 2.5%).
        var inputs = Example(discountRate: 0.03m);
        var scenario = Assert.Single(DiscountedCashFlowCalculator.Compute(inputs).Scenarios);
        var sensitivity = scenario.Sensitivity!;

        Assert.True(scenario.IsAssessable);
        Assert.Equal(5, sensitivity.AssessableCells);

        // Every cell in the −100 bp column is out (2.0% against 2.0%, 2.5% and 3.0%), and so is the one cell where the
        // scenario's own 3.0% meets a terminal growth of 3.0%: equality is not a finite value either.
        var absent = sensitivity.Cells.Where(cell => cell.DiscountDeltaBasisPoints == -100).ToArray();
        Assert.Equal(3, absent.Length);
        Assert.All(absent, cell => Assert.Null(cell.PerShareValue));
        Assert.All(absent, cell => Assert.NotNull(cell.Absence));
        Assert.All(absent, cell => Assert.Null(cell.ChangePercent));
        Assert.Contains("divides by their difference", absent[0].Absence!, StringComparison.Ordinal);

        var atEquality = Assert.Single(sensitivity.Cells, cell => cell.DiscountDeltaBasisPoints == 0 && cell.TerminalGrowthDeltaBasisPoints == 50);
        Assert.Null(atEquality.PerShareValue);
        Assert.False(atEquality.IsBaseCell);
    }

    [Fact]
    public void ADiscountRateAtOrBelowTheTerminalGrowthIsAnAbsenceNotALargeNumber()
    {
        var scenario = Assert.Single(DiscountedCashFlowCalculator.Compute(Example(discountRate: 0.025m)).Scenarios);

        Assert.False(scenario.IsAssessable);
        Assert.Null(scenario.PerShareValue);
        Assert.Null(scenario.EnterpriseValue);
        Assert.Null(scenario.Sensitivity);
        Assert.Contains("0.025000", scenario.Absence!, StringComparison.Ordinal);
        Assert.Contains("finite value", scenario.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void ANonPositiveBaseIsAnAbsenceNamingTheFreeCashFlow()
    {
        var model = DiscountedCashFlowCalculator.Compute(Example(freeCashFlow: 0m));

        Assert.Null(model.FreeCashFlow);
        Assert.All(model.Scenarios, scenario =>
        {
            Assert.False(scenario.IsAssessable);
            Assert.Contains("free cash flow", scenario.Absence!, StringComparison.OrdinalIgnoreCase);
            Assert.Null(scenario.PerShareValue);
        });
    }

    [Fact]
    public void NoShareCountIsAnAbsenceNamingTheShareCount()
    {
        var model = DiscountedCashFlowCalculator.Compute(Example(shares: null));

        Assert.Null(model.SharesOutstanding);
        Assert.All(model.Scenarios, scenario =>
        {
            Assert.False(scenario.IsAssessable);
            Assert.Contains("share count", scenario.Absence!, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(16)]
    public void AHorizonOutsideTheDocumentedBandIsAnAbsence(int horizon)
    {
        var scenario = Assert.Single(DiscountedCashFlowCalculator.Compute(Example(horizon: horizon)).Scenarios);

        Assert.False(scenario.IsAssessable);
        Assert.Contains("outside the 1–15 years", scenario.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void TheValueIsRoundedOnceAtTheBoundaryAndNeverBefore()
    {
        // A projection whose exact per-share value carries far more than four decimals.
        var inputs = Example(horizon: 7, growthRate: 0.113m, discountRate: 0.087m);
        var scenario = Assert.Single(DiscountedCashFlowCalculator.Compute(inputs).Scenarios);

        Assert.True(scenario.IsAssessable);
        Assert.Equal(scenario.PerShareValue, Math.Round(scenario.PerShareValue!.Value, 4, MidpointRounding.AwayFromZero));

        // Every served component carries at most the boundary's four decimals, so no intermediate value leaked its scale.
        Assert.True(DecimalPlaces(scenario.PerShareValue!.Value) <= 4, $"per-share scale {DecimalPlaces(scenario.PerShareValue!.Value)}");
        Assert.True(DecimalPlaces(scenario.EnterpriseValue!.Value) <= 4);
        Assert.True(DecimalPlaces(scenario.TerminalValue!.Value) <= 4);
        Assert.True(DecimalPlaces(scenario.PresentValueOfForecast!.Value) <= 4);
    }

    [Fact]
    public void TheDiscountRateChangesThePresentValuesAndNotTheForecast()
    {
        var lower = Assert.Single(DiscountedCashFlowCalculator.Compute(Example(discountRate: 0.09m)).Scenarios);
        var higher = Assert.Single(DiscountedCashFlowCalculator.Compute(Example(discountRate: 0.11m)).Scenarios);

        // The projected flow is a function of the base and the growth rate only.
        Assert.Equal(lower.FinalYearCashFlow, higher.FinalYearCashFlow);

        Assert.True(lower.PresentValueOfForecast > higher.PresentValueOfForecast);
        Assert.True(lower.PerShareValue > higher.PerShareValue);
    }

    [Fact]
    public void EveryScenarioIsComputedAndTheVersionTravelsWithTheAnswer()
    {
        var inputs = Example() with
        {
            AssumptionSetVersion = 3,
            AssumptionSetFingerprint = "9f2c4a1d5b7e8c0a3d6f9b2e5c8a1d4f7b0e3c6a9d2f5b8e1c4a7d0f3b6e9c2a",
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m, 0.02m, 0.09m),
                Scenario(ValuationScenarioKind.Base, 0.50m, 0.08m, 0.10m),
                Scenario(ValuationScenarioKind.Bull, 0.25m, 0.15m, 0.11m),
            ],
        };

        var model = DiscountedCashFlowCalculator.Compute(inputs);

        Assert.Equal(3, model.Scenarios.Count);
        Assert.Equal(
            [ValuationScenarioKind.Bear, ValuationScenarioKind.Base, ValuationScenarioKind.Bull],
            model.Scenarios.Select(scenario => scenario.Kind).ToArray());

        // A bull case compounding faster at a higher rate is worth more; the bear case less.
        Assert.True(model.Scenarios[2].PerShareValue > model.Scenarios[1].PerShareValue);
        Assert.True(model.Scenarios[0].PerShareValue < model.Scenarios[1].PerShareValue);

        Assert.Contains("version 3", model.Basis, StringComparison.Ordinal);
        Assert.Contains("9f2c4a1d5b7e", model.Basis, StringComparison.Ordinal);
        Assert.All(model.Scenarios, scenario => Assert.NotNull(scenario.Sensitivity));
    }

    [Fact]
    public void TheInheritedSimplificationAndTheNonRecommendationAreNamed()
    {
        var model = DiscountedCashFlowCalculator.Compute(Example());

        Assert.Contains("no net-debt bridge", model.Note, StringComparison.Ordinal);
        Assert.Contains("not a prediction", model.Note, StringComparison.Ordinal);
        Assert.Contains("recommendation", model.Note, StringComparison.Ordinal);
        Assert.Contains("sensitivity grid", model.Note, StringComparison.Ordinal);
    }

    private static ValuationMethodInputs Example(
        decimal freeCashFlow = 200m,
        decimal? shares = 10m,
        decimal growthRate = 0.08m,
        decimal discountRate = 0.10m,
        decimal terminalGrowthRate = 0.025m,
        int horizon = 3) =>
        new(
            Aggregates(freeCashFlow, shares),
            [Scenario(ValuationScenarioKind.Base, 1m, growthRate, discountRate)],
            horizon,
            terminalGrowthRate,
            0.20m,
            0m,
            0m,
            0.4m,
            0.4m,
            0.2m,
            1,
            "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9");

    private static ValuationScenarioParameters Scenario(
        ValuationScenarioKind kind,
        decimal probability,
        decimal growthRate,
        decimal discountRate) =>
        new(kind, probability, growthRate, discountRate, 22.5m, 0.03m);

    private static ValuationAggregates Aggregates(decimal freeCashFlow, decimal? shares) =>
        new(
            800m,
            100m,
            10m,
            freeCashFlow,
            120m,
            20m,
            0.5m,
            ValuationAggregateCalculator.StatementDividendsSource,
            shares,
            shares is null ? null : ValuationAggregateCalculator.DerivedSharesSource,
            190m,
            new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
            4,
            4,
            ValuationAggregateCalculator.FourQuarterBasis,
            null,
            new ValuationStockFacts(5_000m, 3_000m, 900m, 300m, shares, new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc)));

    private static int DecimalPlaces(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}


