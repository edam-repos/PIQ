using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.4</c> (<c>WI-0247</c>): the Gordon dividend value against a hand-computed example, the non-payer as an
/// <b>absence</b> rather than a zero, `r ≤ g` as an absence naming both rates, and the liquidation floor as the recorded
/// balance sheet less the analyst's two authored deductions, with every missing term named.
/// </summary>
/// <remarks>
/// The example is checkable by hand: a trailing dividend of 2.00 grown at 3% and discounted at 10% is 2.06 ÷ 0.07 = 29.4286
/// per share; a balance sheet of 5 000 assets and 3 000 liabilities, less 100 of preferred equity and 400 of intangibles, over
/// ten shares is 150 per share.
/// </remarks>
public sealed class DividendDiscountAndAssetFloorTests
{
    [Fact]
    public void TheGordonValueMatchesAHandComputedExample()
    {
        var model = DividendDiscountCalculator.Compute(Inputs());

        var scenario = Assert.Single(model.Scenarios);

        Assert.True(scenario.IsAssessable, scenario.Absence);
        Assert.Equal(2m, scenario.TrailingDividend);
        Assert.Equal(2.06m, scenario.NextDividend);
        Assert.Equal(29.4286m, scenario.PerShareValue);
        Assert.Equal(2m, model.TrailingDividend);
        Assert.Contains("the statement's dividends per share", model.Basis, StringComparison.Ordinal);
    }

    [Fact]
    public void ANonPayerIsAnAbsenceAndNotAZero()
    {
        var model = DividendDiscountCalculator.Compute(Inputs(dividend: null));

        Assert.All(model.Scenarios, scenario =>
        {
            Assert.False(scenario.IsAssessable);
            Assert.Null(scenario.PerShareValue);
            Assert.Contains("non-payer is not a zero", scenario.Absence!, StringComparison.Ordinal);
        });

        Assert.Contains("No dividend per share is recorded", model.Basis, StringComparison.Ordinal);
    }

    [Fact]
    public void ADiscountRateAtOrBelowTheDividendGrowthIsAnAbsenceNamingBothRates()
    {
        var model = DividendDiscountCalculator.Compute(Inputs() with
        {
            Scenarios = [Scenario(ValuationScenarioKind.Base, 0.10m, 0.10m)],
        });

        var scenario = Assert.Single(model.Scenarios);

        Assert.False(scenario.IsAssessable);
        Assert.Contains("0.100000", scenario.Absence!, StringComparison.Ordinal);
        Assert.Contains("not positive", scenario.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFloorIsTheBalanceSheetLessTheAuthoredDeductions()
    {
        var floor = AssetFloorCalculator.Compute(Inputs());

        Assert.True(floor.IsAssessable, floor.Absence);
        Assert.Equal(5_000m, floor.TotalAssets);
        Assert.Equal(3_000m, floor.TotalLiabilities);
        Assert.Equal(100m, floor.PreferredEquity);
        Assert.Equal(400m, floor.Intangibles);
        Assert.Equal(1_500m, floor.NetTangibleAssets);
        Assert.Equal(150m, floor.PerShareValue);

        // The label is part of the answer: a floor is not a going-concern value.
        Assert.Contains("Liquidation floor", floor.Label, StringComparison.Ordinal);
        Assert.Contains("never averaged into the composite", AssetFloorCalculator.MethodNote, StringComparison.Ordinal);
    }

    [Fact]
    public void AZeroDeductionIsAnAuthoredZeroAndNotAnAbsence()
    {
        var floor = AssetFloorCalculator.Compute(Inputs(preferredEquity: 0m, intangibles: 0m));

        Assert.True(floor.IsAssessable);
        Assert.Equal(2_000m, floor.NetTangibleAssets);
        Assert.Equal(200m, floor.PerShareValue);
    }

    [Fact]
    public void TheFloorNamesEveryMissingTerm()
    {
        var noStocks = AssetFloorCalculator.Compute(Inputs(withStocks: false));

        Assert.False(noStocks.IsAssessable);
        Assert.Contains("total assets", noStocks.Absence!, StringComparison.Ordinal);
        Assert.Contains("total liabilities", noStocks.Absence!, StringComparison.Ordinal);

        var noShares = AssetFloorCalculator.Compute(Inputs(shares: null));

        Assert.False(noShares.IsAssessable);
        Assert.Contains("a share count", noShares.Absence!, StringComparison.Ordinal);
        Assert.Null(noShares.PerShareValue);
    }

    private static ValuationMethodInputs Inputs(
        decimal? dividend = 2m,
        decimal preferredEquity = 100m,
        decimal intangibles = 400m,
        decimal? shares = 10m,
        bool withStocks = true) =>
        new(
            Aggregates(dividend, shares, withStocks),
            [Scenario(ValuationScenarioKind.Base, 0.03m, 0.10m)],
            3,
            0.025m,
            0.20m,
            preferredEquity,
            intangibles,
            0.4m,
            0.4m,
            0.2m,
            1,
            "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9");

    private static ValuationScenarioParameters Scenario(
        ValuationScenarioKind kind,
        decimal dividendGrowthRate,
        decimal discountRate) =>
        new(kind, 1m, 0.08m, discountRate, 22.5m, dividendGrowthRate);

    private static ValuationAggregates Aggregates(decimal? dividend, decimal? shares, bool withStocks) =>
        new(
            800m,
            400m,
            40m,
            200m,
            480m,
            80m,
            dividend,
            dividend is null ? null : ValuationAggregateCalculator.StatementDividendsSource,
            shares,
            shares is null ? null : ValuationAggregateCalculator.DerivedSharesSource,
            190m,
            new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
            4,
            4,
            ValuationAggregateCalculator.FourQuarterBasis,
            null,
            withStocks
                ? new ValuationStockFacts(5_000m, 3_000m, 900m, 300m, shares, new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc))
                : null);
}
