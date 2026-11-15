using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0020's acceptance criteria: growth compares a period with the same fiscal quarter a year earlier,
/// and a comparison against a non-positive base is reported as not computable rather than as a misleading number.
/// </summary>
public sealed class FinancialGrowthCalculatorTests
{
    [Fact]
    public void YearOverYear_ComparesTheSameFiscalQuarterAYearEarlier()
    {
        var history = new[]
        {
            Period(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1000m, 40m, 2m, 100m),
            Period(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), 1100m, 42m, 2.2m, 110m),
            Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), 1200m, 44m, 2.4m, 120m),
            Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1300m, 45m, 2.5m, 130m),
        };

        var growth = FinancialGrowthCalculator.Compute(history);

        var latest = growth.Single(row => row.PeriodEndDate == new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc));

        Assert.True(latest.HasComparison);
        Assert.Equal(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), latest.ComparisonPeriodEndDate);
        Assert.Equal(30m, latest.RevenueGrowthPercent);
        Assert.Equal(5m, latest.GrossMarginChangePoints);
        Assert.Equal(25m, latest.EpsGrowthPercent);
        Assert.Equal(30m, latest.FreeCashFlowGrowthPercent);
    }

    [Fact]
    public void FiftyThreeWeekFiscalCalendar_StillFindsItsCounterpart()
    {
        var history = new[]
        {
            Period(new DateTime(2024, 12, 28, 0, 0, 0, DateTimeKind.Utc), 1000m, 40m, 2m, 100m),
            Period(new DateTime(2025, 12, 27, 0, 0, 0, DateTimeKind.Utc), 1250m, 40m, 2m, 100m),
        };

        var latest = FinancialGrowthCalculator.Latest(history);

        Assert.NotNull(latest);
        Assert.Equal(25m, latest!.RevenueGrowthPercent);
    }

    [Fact]
    public void ComparisonAgainstANonPositiveBase_IsNotComputable()
    {
        var history = new[]
        {
            Period(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1000m, 40m, -1m, 0m),
            Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1300m, 41m, 2m, 50m),
        };

        var latest = FinancialGrowthCalculator.Latest(history);

        Assert.NotNull(latest);
        Assert.Equal(30m, latest!.RevenueGrowthPercent);

        // Revenue had a positive base; EPS and free cash flow did not, and "recovered from a loss" is not a
        // growth percentage.
        Assert.Null(latest.EpsGrowthPercent);
        Assert.Null(latest.FreeCashFlowGrowthPercent);
        Assert.Equal("n/a", FinancialGrowthCalculator.Format(latest.EpsGrowthPercent));
    }

    [Fact]
    public void AHistoryShorterThanAYear_ProducesNoComparison()
    {
        var history = new[]
        {
            Period(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), 1100m, 42m, 2.2m, 110m),
            Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), 1200m, 44m, 2.4m, 120m),
        };

        var growth = FinancialGrowthCalculator.Compute(history);

        Assert.Equal(2, growth.Count);
        Assert.All(growth, row => Assert.False(row.HasComparison));
        Assert.Null(FinancialGrowthCalculator.Latest(history));
    }

    [Fact]
    public void PeriodsWithoutACounterpart_AreReportedAsSuchAndDoNotThrow()
    {
        var history = new[]
        {
            Period(new DateTime(2024, 3, 31, 0, 0, 0, DateTimeKind.Utc), 900m, 38m, 1.8m, 90m),
            Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), 1200m, 44m, 2.4m, 120m),
        };

        var growth = FinancialGrowthCalculator.Compute(history);

        Assert.Equal(2, growth.Count);
        Assert.All(growth, row => Assert.Null(row.RevenueGrowthPercent));
    }

    [Fact]
    public void Growth_IsOrderedOldestFirst()
    {
        var history = new[]
        {
            Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1300m, 45m, 2.5m, 130m),
            Period(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1000m, 40m, 2m, 100m),
        };

        var growth = FinancialGrowthCalculator.Compute(history);

        Assert.Equal(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), growth[0].PeriodEndDate);
        Assert.Equal(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), growth[1].PeriodEndDate);
    }

    private static FinancialPeriod Period(
        DateTime periodEnd,
        decimal revenue,
        decimal grossMarginPercent,
        decimal eps,
        decimal freeCashFlow) =>
        new()
        {
            FinancialPeriodId = Guid.NewGuid(),
            PeriodEndDate = periodEnd,
            FiscalQuarter = $"Q{((periodEnd.Month - 1) / 3) + 1}",
            FiscalYear = periodEnd.Year.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Revenue = revenue,
            GrossMarginPercent = grossMarginPercent,
            EPS = eps,
            FreeCashFlow = freeCashFlow,
        };
}
