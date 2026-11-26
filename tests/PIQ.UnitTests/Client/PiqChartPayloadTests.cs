using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the three payload builders the chart components draw from (<c>WI-0037</c>, <c>WI-0038</c>, <c>DEC-070</c>,
/// <c>DEC-072</c>): one recorded session becomes one candle in the order the route returned it, a recorded attribution
/// stays three recorded components with no sum of its own, and a surface leaves a cell the platform did not record
/// empty rather than filling it with a zero or a neighbour.
/// </summary>
public sealed class PiqChartPayloadTests
{
    [Fact]
    public void AnEmptyBarSeriesProducesNoCandleSoTheViewCanShowAnAbsence()
    {
        Assert.Empty(PiqCandleSeries.From([]));
    }

    [Fact]
    public void EachRecordedSessionBecomesOneCandleInTheOrderTheRouteReturnedThem()
    {
        var bars = new[]
        {
            Bar("2026-11-02", 10m, 12m, 9m, 11m, 100),
            Bar("2026-11-03", 11m, 13m, 10m, 10.5m, 200),
        };

        var candles = PiqCandleSeries.From(bars);

        Assert.Equal(2, candles.Count);
        Assert.Equal("2026-11-02", candles[0].Time);
        Assert.Equal("2026-11-03", candles[1].Time);
        Assert.Equal(10m, candles[0].Open);
        Assert.Equal(12m, candles[0].High);
        Assert.Equal(9m, candles[0].Low);
        Assert.Equal(11m, candles[0].Close);
        Assert.Equal(100, candles[0].Volume);
    }

    [Fact]
    public void TheCandleCarriesTheRecordedPricesUnchangedRatherThanASmoothedOrAdjustedVersion()
    {
        var bars = new[] { Bar("2026-11-02", 12.345678m, 13.1m, 11.9m, 10.111m, 42) };

        var candle = Assert.Single(PiqCandleSeries.From(bars));

        Assert.Equal(12.345678m, candle.Open);
        Assert.Equal(10.111m, candle.Close);
    }

    [Fact]
    public void ARecordedCloseAtOrAboveTheOpenMarksTheCandleUpAndBelowItMarksItDown()
    {
        var bars = new[]
        {
            Bar("2026-11-02", 10m, 12m, 9m, 12m, 1),
            Bar("2026-11-03", 10m, 12m, 9m, 10m, 2),
            Bar("2026-11-04", 10m, 12m, 9m, 9.5m, 3),
        };

        var candles = PiqCandleSeries.From(bars);

        Assert.True(candles[0].IsUp);
        Assert.True(candles[1].IsUp);
        Assert.False(candles[2].IsUp);
        Assert.Equal(3, candles[2].Volume);
    }

    [Fact]
    public void ARecordedSessionIsFormattedAsTheLibrariesBusinessDay()
    {
        Assert.Equal("2026-11-02", PiqCandleSeries.BusinessDay(new DateTime(2026, 11, 2, 15, 30, 0)));
    }

    [Fact]
    public void TheAttributionBreakdownIsTheThreeRecordedComponentsInThePlatformsOrder()
    {
        var components = PiqAttributionBreakdown.From(Attribution());

        Assert.Equal(3, components.Count);
        Assert.Equal(PiqAttributionBreakdown.CapitalGainLabel, components[0].Label);
        Assert.Equal(PiqAttributionBreakdown.PremiumIncomeLabel, components[1].Label);
        Assert.Equal(PiqAttributionBreakdown.DividendLabel, components[2].Label);
        Assert.Equal(4.25m, components[0].Value);
        Assert.Equal(1.75m, components[1].Value);
        Assert.Equal(0.5m, components[2].Value);
    }

    [Fact]
    public void TheBreakdownAddsNothingUpBecauseTheRecordedTotalIsThePlatformsOwnNumber()
    {
        // The recorded total deliberately disagrees with the parts: the view must show the platform's total and say the
        // components do not reconcile, not quietly replace it with a sum computed here (DEC-035, DEC-044).
        var attribution = Attribution() with { TotalReturn = 99m, ComponentsReconcile = false };

        var components = PiqAttributionBreakdown.From(attribution);

        Assert.Equal(3, components.Count);
        Assert.Equal(99m, attribution.TotalReturn);
        Assert.DoesNotContain(components, component => component.Value == 99m);
    }

    [Fact]
    public void ASurfaceWithNoContractOfTheChosenTypeIsNotPlottable()
    {
        var grid = PiqSurfaceGrid.From([Contract("Call", 100m, "2027-01-15", delta: 0.5m)], "Put", PiqSurfaceMeasure.Delta);

        Assert.False(grid.IsPlottable);
        Assert.Empty(grid.Strikes);
        Assert.Empty(grid.Expirations);
        Assert.Empty(grid.Values);
    }

    [Fact]
    public void TheSurfaceAxesAreTheRecordedStrikesAndExpirationsInAscendingOrder()
    {
        var contracts = new[]
        {
            Contract("Call", 110m, "2027-02-19", delta: 0.4m),
            Contract("Call", 100m, "2027-01-15", delta: 0.6m),
            Contract("Call", 105m, "2027-01-15", delta: 0.5m),
        };

        var grid = PiqSurfaceGrid.From(contracts, "Call", PiqSurfaceMeasure.Delta);

        Assert.Equal([100m, 105m, 110m], grid.Strikes);
        Assert.Equal(2, grid.Expirations.Count);
        Assert.Equal(new DateTime(2027, 1, 15), grid.Expirations[0]);
        Assert.Equal(3, grid.RecordedCells);
    }

    [Fact]
    public void ACellTheRecordedChainDoesNotCoverStaysEmptyInsteadOfBecomingZero()
    {
        var contracts = new[]
        {
            Contract("Call", 100m, "2027-01-15", delta: 0.6m),
            Contract("Call", 110m, "2027-02-19", delta: 0.4m),
        };

        var grid = PiqSurfaceGrid.From(contracts, "Call", PiqSurfaceMeasure.Delta);

        // Row 0 (January): 100 recorded, 110 absent. Row 1 (February): 100 absent, 110 recorded.
        Assert.Equal(0.6m, grid.Values[0][0]);
        Assert.Null(grid.Values[0][1]);
        Assert.Null(grid.Values[1][0]);
        Assert.Equal(0.4m, grid.Values[1][1]);
        Assert.Equal(2, grid.RecordedCells);
        Assert.Equal(0, grid.Collisions);
    }

    [Fact]
    public void TwoRecordedContractsInOneCellPlotTheLastOneAndAreCountedRatherThanAveraged()
    {
        var contracts = new[]
        {
            Contract("Call", 100m, "2027-01-15", delta: 0.6m),
            Contract("Call", 100m, "2027-01-15", delta: 0.2m),
        };

        var grid = PiqSurfaceGrid.From(contracts, "Call", PiqSurfaceMeasure.Delta);

        Assert.Equal(0.2m, grid.Values[0][0]);
        Assert.Equal(1, grid.RecordedCells);
        Assert.Equal(1, grid.Collisions);
    }

    [Fact]
    public void TheSurfacePlotsOnlyTheRecordedOptionType()
    {
        var contracts = new[]
        {
            Contract("Call", 100m, "2027-01-15", delta: 0.6m, impliedVolatility: 0.31m),
            Contract("Put", 100m, "2027-01-15", delta: -0.4m, impliedVolatility: 0.42m),
        };

        var calls = PiqSurfaceGrid.From(contracts, "call", PiqSurfaceMeasure.ImpliedVolatility);
        var puts = PiqSurfaceGrid.From(contracts, "Put", PiqSurfaceMeasure.ImpliedVolatility);

        Assert.Equal(0.31m, calls.Values[0][0]);
        Assert.Equal(0.42m, puts.Values[0][0]);
        Assert.Equal(PiqSurfaceMeasure.ImpliedVolatility, calls.Measured);
    }

    [Fact]
    public void EverySurfaceMeasureReadsItsOwnRecordedColumn()
    {
        var contract = Contract("Call", 100m, "2027-01-15", delta: 0.6m, impliedVolatility: 0.31m);

        Assert.Equal(0.31m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.ImpliedVolatility, contract));
        Assert.Equal(0.6m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.Delta, contract));
        Assert.Equal(0.03m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.Gamma, contract));
        Assert.Equal(-0.01m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.Theta, contract));
        Assert.Equal(0.12m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.Vega, contract));
        Assert.Equal(0.02m, PiqSurfaceMeasureReader.Read(PiqSurfaceMeasure.Rho, contract));
        Assert.Equal("Implied volatility", PiqSurfaceMeasureReader.Name(PiqSurfaceMeasure.ImpliedVolatility));
        Assert.Equal("Delta", PiqSurfaceMeasureReader.Name(PiqSurfaceMeasure.Delta));
    }

    [Fact]
    public void AReadThatServedNoMovingAverageProducesNoLineRatherThanAnEmptyOne()
    {
        // "No line" is null, not a series of zero points that a chart could draw as a flat line (DEC-080, DEC-082).
        Assert.Null(PiqMovingAverageLine.From(null));
        Assert.Null(PiqMovingAverageLine.From(new RecordedMovingAverage(50, "MA-50", 250, 0, [], "not enough history")));
    }

    [Fact]
    public void TheLineKeepsThePlatformsLabelAndValuesUnchanged()
    {
        var served = new RecordedMovingAverage(
            3,
            "MA-3",
            5,
            3,
            [
                new RecordedMovingAveragePoint(new DateTime(2026, 11, 4), 11m, new DateTime(2026, 11, 2), new DateTime(2026, 11, 4), 3, "abc"),
                new RecordedMovingAveragePoint(new DateTime(2026, 11, 5), 12.5m, new DateTime(2026, 11, 3), new DateTime(2026, 11, 5), 3, "def"),
            ],
            null);

        var line = PiqMovingAverageLine.From(served);

        Assert.NotNull(line);
        Assert.Equal("MA-3", line!.Label);
        Assert.Equal(2, line.Points.Count);
        Assert.Equal("2026-11-04", line.Points[0].Time);
        Assert.Equal(11m, line.Points[0].Value);
        Assert.Equal("2026-11-05", line.Points[1].Time);
        Assert.Equal(12.5m, line.Points[1].Value);
    }

    private static RecordedBar Bar(
        string tradingDate,
        decimal open,
        decimal high,
        decimal low,
        decimal close,
        long volume) =>
        new(DateTime.Parse(tradingDate, System.Globalization.CultureInfo.InvariantCulture), open, high, low, close, volume);

    private static RecordedAttribution Attribution() => new(
        new DateTime(2026, 11, 20),
        PIQ.Domain.Analytics.PositionStrategy.CoveredCall,
        4.25m,
        1.75m,
        0.5m,
        6.5m,
        1.42m,
        8.75m,
        true,
        "Capital gain plus premium plus dividends.",
        ["TradeBars: 250 sessions"]);

    private static RecordedOptionContract Contract(
        string optionType,
        decimal strike,
        string expiration,
        decimal delta,
        decimal impliedVolatility = 0.3m) =>
        new(
            $"{optionType}-{strike}-{expiration}",
            optionType,
            strike,
            DateTime.Parse(expiration, System.Globalization.CultureInfo.InvariantCulture),
            1.0m,
            1.2m,
            1.1m,
            10,
            100,
            impliedVolatility,
            delta,
            0.03m,
            -0.01m,
            0.12m,
            0.02m);
}
