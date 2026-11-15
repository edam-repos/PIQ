using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Year-over-year change of one financial period against its prior-year counterpart. Nulls mean "not
/// computable from the recorded history", never zero: a growth rate against a negative or absent base is not
/// a smaller growth rate, it is an undefined one (PIQ 05, Domain 4).
/// </summary>
/// <param name="PeriodEndDate">Period the growth is measured for.</param>
/// <param name="ComparisonPeriodEndDate">Prior-year period it was measured against, when one was found.</param>
/// <param name="RevenueGrowthPercent">Revenue growth, when the prior-year revenue was positive.</param>
/// <param name="GrossMarginChangePoints">Gross margin change in percentage points.</param>
/// <param name="EpsGrowthPercent">Diluted EPS growth, when the prior-year EPS was positive.</param>
/// <param name="FreeCashFlowGrowthPercent">Free cash flow growth, when the prior-year value was positive.</param>
public sealed record YearOverYearGrowth(
    DateTime PeriodEndDate,
    DateTime? ComparisonPeriodEndDate,
    decimal? RevenueGrowthPercent,
    decimal? GrossMarginChangePoints,
    decimal? EpsGrowthPercent,
    decimal? FreeCashFlowGrowthPercent)
{
    /// <summary>Whether a prior-year period was found at all.</summary>
    public bool HasComparison => ComparisonPeriodEndDate is not null;
}

/// <summary>
/// Computes year-over-year growth for a company's reported history (WI-0020). One definition, chosen once:
/// the comparison period is the one whose period end falls closest to the same date one year earlier, within
/// <see cref="ToleranceDays"/> — that is the same fiscal quarter a year earlier, which is what "YoY" means for
/// a quarterly statement series. Trailing-twelve-month growth is deliberately not computed (DEC-028).
/// </summary>
public static class FinancialGrowthCalculator
{
    /// <summary>
    /// How far a period end may sit from the prior-year date and still count as its counterpart. A 52/53-week
    /// fiscal calendar moves a quarter end by a few days, not by a month.
    /// </summary>
    public const int ToleranceDays = 45;

    /// <summary>Computes growth for every period that has a prior-year counterpart.</summary>
    /// <param name="history">Reported periods, in any order.</param>
    /// <returns>One row per comparable period, oldest first.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is null.</exception>
    public static IReadOnlyList<YearOverYearGrowth> Compute(IEnumerable<FinancialPeriod> history)
    {
        ArgumentNullException.ThrowIfNull(history);

        var periods = history
            .OrderBy(period => period.PeriodEndDate)
            .ToArray();

        var results = new List<YearOverYearGrowth>(periods.Length);

        foreach (var period in periods)
        {
            var target = period.PeriodEndDate.AddYears(-1);
            FinancialPeriod? comparison = null;
            var bestDistance = double.MaxValue;

            foreach (var candidate in periods)
            {
                if (ReferenceEquals(candidate, period) || candidate.PeriodEndDate >= period.PeriodEndDate)
                {
                    continue;
                }

                var distance = Math.Abs((candidate.PeriodEndDate - target).TotalDays);
                if (distance <= ToleranceDays && distance < bestDistance)
                {
                    comparison = candidate;
                    bestDistance = distance;
                }
            }

            results.Add(comparison is null
                ? new YearOverYearGrowth(period.PeriodEndDate, null, null, null, null, null)
                : Compare(period, comparison));
        }

        return results;
    }

    /// <summary>Returns the most recent period with a prior-year counterpart, when any exists.</summary>
    /// <param name="history">Reported periods.</param>
    /// <returns>The latest comparable growth row, or <c>null</c> when the history is too short.</returns>
    public static YearOverYearGrowth? Latest(IEnumerable<FinancialPeriod> history)
    {
        ArgumentNullException.ThrowIfNull(history);

        return Compute(history).LastOrDefault(growth => growth.HasComparison);
    }

    private static YearOverYearGrowth Compare(FinancialPeriod current, FinancialPeriod comparison) =>
        new(
            current.PeriodEndDate,
            comparison.PeriodEndDate,
            GrowthPercent(current.Revenue, comparison.Revenue),
            Math.Round(current.GrossMarginPercent - comparison.GrossMarginPercent, 2, MidpointRounding.AwayFromZero),
            GrowthPercent(current.EPS, comparison.EPS),
            GrowthPercent(current.FreeCashFlow, comparison.FreeCashFlow));

    /// <summary>
    /// Growth against a positive base. A zero or negative base makes the percentage meaningless — dividing by
    /// it would report a recovery from a loss as a small decline — so the answer is "not computable", not a
    /// number the platform would then be asked to explain.
    /// </summary>
    private static decimal? GrowthPercent(decimal current, decimal comparison)
    {
        if (comparison <= 0m)
        {
            return null;
        }

        var growth = (current - comparison) / comparison * 100m;

        return Math.Round(growth, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Formats a growth value for diagnostics and evidence lines.</summary>
    /// <param name="value">Growth value, possibly not computable.</param>
    /// <returns>The value to two decimals, or <c>n/a</c>.</returns>
    public static string Format(decimal? value) =>
        value is null ? "n/a" : value.Value.ToString("0.##", CultureInfo.InvariantCulture);
}
