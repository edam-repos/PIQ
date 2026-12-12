using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.1</c> and <c>WI-0239</c>: a trailing-twelve-month figure is a sum over an identified run of four
/// consecutive quarters (or the latest annual period when that is the most recent row), never "the last four rows"; a
/// share count exists only where net income and EPS are both positive; dividends are summed over the year ending at the
/// last recorded session rather than at the wall clock; and every method the record cannot support is named with the fact
/// it lacks rather than estimated.
/// </summary>
public sealed class ValuationInputsTests
{
    private static readonly DateTime LastSession = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheBasisNamesFourConsecutiveQuartersAndTheirFiguresAreSummed()
    {
        var periods = Quarters(
            (2025, 3, 31, 200m, 100m, 10m, 50m),
            (2025, 6, 30, 200m, 100m, 10m, 50m),
            (2025, 9, 30, 200m, 100m, 10m, 50m),
            (2025, 12, 31, 200m, 100m, 10m, 50m));

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        Assert.Equal(ValuationAggregateCalculator.FourQuarterBasis, aggregates.Basis);
        Assert.Null(aggregates.Absence);
        Assert.Equal(800m, aggregates.Revenue);
        Assert.Equal(400m, aggregates.NetIncome);
        Assert.Equal(40m, aggregates.Eps);
        Assert.Equal(200m, aggregates.FreeCashFlow);
        Assert.Equal(4, aggregates.PeriodsRead);
        Assert.Equal(4, aggregates.QuarterlyPeriods);
    }

    [Fact]
    public void AQuarterlySeriesWithAGapIsNotSummedAsATrailingYear()
    {
        // Four quarterly rows, but the fourth is a year after the third: summing them would add thirteen months.
        var periods = Quarters(
            (2025, 3, 31, 200m, 100m, 10m, 50m),
            (2025, 6, 30, 200m, 100m, 10m, 50m),
            (2025, 9, 30, 200m, 100m, 10m, 50m),
            (2026, 9, 30, 200m, 100m, 10m, 50m));

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        Assert.Equal(ValuationAggregateCalculator.NoBasis, aggregates.Basis);
        Assert.NotNull(aggregates.Absence);
        Assert.Null(aggregates.Revenue);
        Assert.False(aggregates.HasTrailingTwelveMonths);
        Assert.Contains("4 statement period(s)", aggregates.Absence!);
    }

    [Fact]
    public void TheLatestAnnualPeriodIsUsedAsItStandsWhenItIsTheMostRecentRow()
    {
        var periods = new[]
        {
            Period(2024, 12, 31, "FY", 900m, 300m, 30m, 120m),
            Period(2025, 12, 31, "FY", 1_000m, 350m, 35m, 140m),
        };

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        Assert.Equal(ValuationAggregateCalculator.AnnualBasis, aggregates.Basis);
        Assert.Equal(1_000m, aggregates.Revenue);
        Assert.Equal(35m, aggregates.Eps);
        Assert.Equal(0, aggregates.QuarterlyPeriods);
    }

    [Fact]
    public void AStaleAnnualPeriodIsNotUsedWhenLaterQuartersAreRecorded()
    {
        var periods = new[]
        {
            Period(2025, 9, 30, "Q3", 200m, 100m, 10m, 50m),
            Period(2025, 12, 31, "Q4", 200m, 100m, 10m, 50m),
            Period(2026, 3, 31, "Q1", 210m, 105m, 10.5m, 55m),
        };

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        // Two quarters and no later annual row: a stale fiscal year would be a different measurement, not a TTM.
        Assert.Equal(ValuationAggregateCalculator.NoBasis, aggregates.Basis);
        Assert.Null(aggregates.Revenue);
        Assert.Contains("3 statement period(s)", aggregates.Absence!);
    }

    [Fact]
    public void SharesAreDerivedFromNetIncomeOverEps()
    {
        var periods = Quarters(
            (2025, 3, 31, 200m, 100m, 10m, 50m),
            (2025, 6, 30, 200m, 100m, 10m, 50m),
            (2025, 9, 30, 200m, 100m, 10m, 50m),
            (2025, 12, 31, 200m, 100m, 10m, 50m));

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        // 400 of net income over 40 of EPS is a share count of ten — the derivation is stated, not hidden.
        Assert.Equal(10m, aggregates.SharesOutstanding);
    }

    [Fact]
    public void ALossMakingYearYieldsNoShareCount()
    {
        var periods = Quarters(
            (2025, 3, 31, 200m, -100m, -10m, -50m),
            (2025, 6, 30, 200m, -100m, -10m, -50m),
            (2025, 9, 30, 200m, -100m, -10m, -50m),
            (2025, 12, 31, 200m, -100m, -10m, -50m));

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        // A negative share count is not a fact, and dividing by a negative EPS would invert the multiple.
        Assert.Null(aggregates.SharesOutstanding);
        Assert.Equal(-40m, aggregates.Eps);
    }

    [Fact]
    public void DividendsAreSummedOverTheYearEndingAtTheLastRecordedSession()
    {
        var bars = new[]
        {
            new ValuationBar(LastSession.AddDays(-400), 90m, 0.50m),
            new ValuationBar(LastSession.AddDays(-300), 95m, 0.25m),
            new ValuationBar(LastSession.AddDays(-120), 100m, 0.25m),
            new ValuationBar(LastSession.AddDays(-10), 101m, 0m),
            new ValuationBar(LastSession, 102m, 0m),
        };

        var aggregates = ValuationAggregateCalculator.Compute([], bars);

        // The 400-day-old payment is outside the window; the two inside it are summed, and the close is the last bar.
        Assert.Equal(0.50m, aggregates.DividendsPerShare);
        Assert.Equal(LastSession, aggregates.LastSession);
        Assert.Equal(102m, aggregates.LastClose);
    }

    [Fact]
    public void ANonPayerIsAbsentRatherThanZeroAndTheModelIsNotAppliedToIt()
    {
        var bars = new[]
        {
            new ValuationBar(LastSession.AddDays(-5), 100m, 0m),
            new ValuationBar(LastSession, 101m, 0m),
        };

        var aggregates = ValuationAggregateCalculator.Compute([], bars);
        var coverage = ValuationCoverageCalculator.Assess(aggregates);

        Assert.Null(aggregates.DividendsPerShare);

        var dividend = coverage.Single(row => row.Method == ValuationMethods.DividendDiscount);
        Assert.False(dividend.IsAssessable);
        Assert.Contains("No dividend is recorded", dividend.Reason);
        Assert.Contains("not valued at zero", dividend.Reason);
    }

    [Fact]
    public void EveryMethodTheRecordSupportsIsAssessableAndEveryOtherNamesTheFactItLacks()
    {
        var periods = Quarters(
            (2025, 3, 31, 200m, 100m, 10m, 50m),
            (2025, 6, 30, 200m, 100m, 10m, 50m),
            (2025, 9, 30, 200m, 100m, 10m, 50m),
            (2025, 12, 31, 200m, 100m, 10m, 50m));

        var bars = new[] { new ValuationBar(LastSession, 190m, 0m) };
        var coverage = ValuationCoverageCalculator.Assess(ValuationAggregateCalculator.Compute(periods, bars));

        Assert.Equal(4, coverage.Count);
        Assert.True(coverage.Single(row => row.Method == ValuationMethods.DiscountedCashFlow).IsAssessable);
        Assert.True(coverage.Single(row => row.Method == ValuationMethods.PeerMultiples).IsAssessable);

        var assetBased = coverage.Single(row => row.Method == ValuationMethods.AssetBased);
        Assert.False(assetBased.IsAssessable);
        Assert.Contains("total assets", assetBased.Reason);
    }

    [Fact]
    public void ARecordWithNoStatementsSaysSoRatherThanReturningZeros()
    {
        var aggregates = ValuationAggregateCalculator.Compute([], [new ValuationBar(LastSession, 330.97m, 0m)]);

        Assert.Equal(0, aggregates.PeriodsRead);
        Assert.Null(aggregates.Revenue);
        Assert.Null(aggregates.Eps);
        Assert.Null(aggregates.SharesOutstanding);
        Assert.Equal(330.97m, aggregates.LastClose);
        Assert.Contains("0 statement period(s)", aggregates.Absence!);

        var dcf = ValuationCoverageCalculator
            .Assess(aggregates)
            .Single(row => row.Method == ValuationMethods.DiscountedCashFlow);

        Assert.False(dcf.IsAssessable);
        Assert.Contains("free cash flow", dcf.Reason);
        Assert.Contains("share count", dcf.Reason);
    }

    [Fact]
    public void AFiscalYearIsRolledForwardWithTheQuarterThatFollowsIt()
    {
        // What a real filer's record looks like: a 10-K reports the year (2026-06-30), then Q1 of the next year arrives
        // on its own. There is no standalone fourth quarter, so the twelve months behind the Q1 are the year plus the
        // new quarter less the same quarter a year earlier.
        var periods = new[]
        {
            Period(2025, 9, 30, "Q1", 200m, 100m, 1m, 60m),
            Period(2026, 6, 30, "FY", 1_000m, 500m, 5m, 300m),
            Period(2026, 9, 30, "Q1", 220m, 110m, 1.1m, 66m),
        };

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        Assert.Equal(ValuationAggregateCalculator.StubBasis, aggregates.Basis);
        Assert.Null(aggregates.Absence);
        Assert.Equal(1_020m, aggregates.Revenue);
        Assert.Equal(510m, aggregates.NetIncome);
        Assert.Equal(5.1m, aggregates.Eps);
        Assert.Equal(306m, aggregates.FreeCashFlow);
    }

    [Fact]
    public void AStubWithoutItsPriorYearQuarterIsRefusedRatherThanApproximated()
    {
        // The year and the new quarter are recorded, the matching quarter a year earlier is not: twelve months cannot be
        // assembled, and eleven months dressed as a year would be a different measurement.
        var periods = new[]
        {
            Period(2026, 6, 30, "FY", 1_000m, 500m, 5m, 300m),
            Period(2026, 9, 30, "Q1", 220m, 110m, 1.1m, 66m),
        };

        var aggregates = ValuationAggregateCalculator.Compute(periods, []);

        Assert.Equal(ValuationAggregateCalculator.NoBasis, aggregates.Basis);
        Assert.NotNull(aggregates.Absence);
        Assert.Null(aggregates.Revenue);
        Assert.Contains("2 statement period(s)", aggregates.Absence!);
    }

    [Fact]
    public void AQuarterlyLabelIsRecognisedAndAnAnnualOneIsNotAQuarter()
    {
        Assert.True(ValuationAggregateCalculator.IsQuarter("Q1"));
        Assert.True(ValuationAggregateCalculator.IsQuarter("q4"));
        Assert.False(ValuationAggregateCalculator.IsQuarter("FY"));
        Assert.False(ValuationAggregateCalculator.IsQuarter(string.Empty));
        Assert.False(ValuationAggregateCalculator.IsQuarter(null));

        Assert.True(ValuationAggregateCalculator.IsAnnual("FY"));
        Assert.True(ValuationAggregateCalculator.IsAnnual("fy"));
        Assert.False(ValuationAggregateCalculator.IsAnnual("Q2"));
    }

    private static ValuationStatementPeriod Period(
        int year,
        int month,
        int day,
        string fiscalQuarter,
        decimal revenue,
        decimal netIncome,
        decimal eps,
        decimal freeCashFlow) =>
        new(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc), fiscalQuarter, revenue, netIncome, eps, freeCashFlow);

    private static ValuationStatementPeriod[] Quarters(
        params (int Year, int Month, int Day, decimal Revenue, decimal NetIncome, decimal Eps, decimal FreeCashFlow)[] rows) =>
        rows.Select(row => Period(
                row.Year,
                row.Month,
                row.Day,
                $"Q{((row.Month - 1) / 3) + 1}",
                row.Revenue,
                row.NetIncome,
                row.Eps,
                row.FreeCashFlow))
            .ToArray();
}
