namespace PIQ.Domain.Analytics;

/// <summary>
/// One recorded statement period as a valuation reads it (<c>WAVE-4.1</c>, PIQ 09 §3.1): the period end, the fiscal label
/// that tells an annual period from a quarter, and the four statement figures the methods need.
/// </summary>
/// <remarks>
/// The canonical series mixes annual and quarterly periods — the SEC reader writes one row per period end from whatever
/// 10-K and 10-Q facts the payload carries — so a trailing-twelve-month figure may only be summed over an identified
/// run of quarters (<c>DEC-042</c>'s posture: an unprovable aggregate is absent, never approximate).
/// </remarks>
/// <param name="PeriodEndDate">Last day of the reporting period.</param>
/// <param name="FiscalQuarter">Recorded fiscal label; <c>FY</c> marks an annual period.</param>
/// <param name="Revenue">Revenue recorded for the period.</param>
/// <param name="NetIncome">Net income recorded for the period.</param>
/// <param name="Eps">Earnings per share recorded for the period.</param>
/// <param name="FreeCashFlow">Free cash flow recorded for the period.</param>
public readonly record struct ValuationStatementPeriod(
    DateTime PeriodEndDate,
    string FiscalQuarter,
    decimal Revenue,
    decimal NetIncome,
    decimal Eps,
    decimal FreeCashFlow);

/// <summary>
/// One recorded session as a valuation reads it (<c>WAVE-4.1</c>): the close the methods price against and the dividend
/// the ingestion path recorded for that session, when it recorded one.
/// </summary>
/// <param name="TradingDate">Session the bar belongs to.</param>
/// <param name="Close">Recorded closing price.</param>
/// <param name="Dividend">Dividend per share recorded for the session; zero when none was recorded.</param>
public readonly record struct ValuationBar(DateTime TradingDate, decimal Close, decimal Dividend);

/// <summary>
/// The trailing-twelve-month aggregates and the price the valuation methods read (<c>WAVE-4.1</c>), with the basis that
/// produced them and the reason when they could not be produced.
/// </summary>
/// <remarks>
/// Every member is nullable for one reason: an absent figure is a fact about the record, and a zero would claim a filed
/// zero the record cannot prove (<c>DEC-042</c>). <see cref="Basis"/> and <see cref="Absence"/> travel with the numbers so
/// a reader can see which statement run the aggregate came from without re-deriving it.
/// </remarks>
/// <param name="Revenue">Trailing-twelve-month revenue, when the record supports one.</param>
/// <param name="NetIncome">Trailing-twelve-month net income, when the record supports one.</param>
/// <param name="Eps">Trailing-twelve-month earnings per share, when the record supports one.</param>
/// <param name="FreeCashFlow">Trailing-twelve-month free cash flow, when the record supports one.</param>
/// <param name="DividendsPerShare">Dividends recorded per share over the trailing twelve months, when any were recorded.</param>
/// <param name="SharesOutstanding">Share count derived from net income ÷ EPS, when both are positive.</param>
/// <param name="LastClose">Close of the most recent recorded session.</param>
/// <param name="LastSession">Most recent recorded session, when bars are recorded.</param>
/// <param name="LastPeriodEnd">End of the most recent recorded statement period.</param>
/// <param name="PeriodsRead">Statement periods the aggregate read.</param>
/// <param name="QuarterlyPeriods">How many of them carry a quarterly fiscal label.</param>
/// <param name="Basis">How the trailing-twelve-month figure was produced, or why it was not.</param>
/// <param name="Absence">The reason no trailing-twelve-month figure exists, or <c>null</c> when one does.</param>
public sealed record ValuationAggregates(
    decimal? Revenue,
    decimal? NetIncome,
    decimal? Eps,
    decimal? FreeCashFlow,
    decimal? DividendsPerShare,
    decimal? SharesOutstanding,
    decimal? LastClose,
    DateTime? LastSession,
    DateTime? LastPeriodEnd,
    int PeriodsRead,
    int QuarterlyPeriods,
    string Basis,
    string? Absence)
{
    /// <summary>Whether the record supported a trailing-twelve-month figure at all.</summary>
    public bool HasTrailingTwelveMonths => Absence is null;
}

/// <summary>
/// Whether one of PIQ 09's four fundamental methods can be evaluated against the record as it stands, and the reason when
/// it cannot (<c>WAVE-4.1</c>). A method is assessable when every fact it needs is recorded; it is never assessable
/// "approximately".
/// </summary>
/// <param name="Method">Method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="IsAssessable">Whether every fact the method needs is recorded.</param>
/// <param name="Reason">What the method would read, or what the record does not carry for it.</param>
public sealed record ValuationMethodCoverage(string Method, bool IsAssessable, string Reason);

/// <summary>The method identifiers PIQ 09 §3 names, as they travel in the payload.</summary>
public static class ValuationMethods
{
    /// <summary>Discounted cash flow (PIQ 09 §3.1).</summary>
    public const string DiscountedCashFlow = "DiscountedCashFlow";

    /// <summary>Comparable-company multiples (PIQ 09 §3.2).</summary>
    public const string PeerMultiples = "PeerMultiples";

    /// <summary>The dividend discount model (PIQ 09 §3.3).</summary>
    public const string DividendDiscount = "DividendDiscount";

    /// <summary>Asset-based net tangible value (PIQ 09 §3.4).</summary>
    public const string AssetBased = "AssetBased";

    /// <summary>Every method, in the specification's order.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        DiscountedCashFlow,
        PeerMultiples,
        DividendDiscount,
        AssetBased,
    ];
}

/// <summary>
/// The platform's trailing-twelve-month and per-share arithmetic over recorded statements and bars (<c>WAVE-4.1</c>,
/// PIQ 09 §3.1). Pure: no clock, no I/O and no rounding before the boundary.
/// </summary>
/// <remarks>
/// The one rule this type exists to enforce is that a trailing-twelve-month figure is a sum over an <em>identified</em>
/// run of four consecutive quarters, or the latest annual period when that is the most recent row — never "the last four
/// rows", which would add a fiscal year to three quarters.
/// </remarks>
public static class ValuationAggregateCalculator
{
    /// <summary>Quarters a trailing-twelve-month figure sums.</summary>
    public const int TrailingQuarterCount = 4;

    /// <summary>Shortest gap, in days, between two consecutive quarterly period ends.</summary>
    public const int MinimumQuarterGapDays = 60;

    /// <summary>Longest gap, in days, between two consecutive quarterly period ends.</summary>
    public const int MaximumQuarterGapDays = 110;

    /// <summary>Window, in days, over which recorded dividends are summed.</summary>
    public const int DividendWindowDays = 365;

    /// <summary>The fiscal label an annual period carries.</summary>
    public const string AnnualLabel = "FY";

    /// <summary>Basis reported when four consecutive quarters were summed.</summary>
    public const string FourQuarterBasis = "four consecutive quarters";

    /// <summary>Basis reported when a fiscal year was rolled forward with the quarters that follow it.</summary>
    public const string StubBasis =
        "latest fiscal year plus the quarters that follow it, less the same quarters a year earlier";

    /// <summary>Basis reported when the latest annual period was used as it stands.</summary>
    public const string AnnualBasis = "latest annual period";

    /// <summary>Basis reported when neither run exists.</summary>
    public const string NoBasis = "no trailing-twelve-month figure";

    /// <summary>Days either side of "a year earlier" within which a prior-year quarter is matched.</summary>
    public const int PriorYearToleranceDays = 45;

    /// <summary>Most quarters that may follow a fiscal year before the stub stops being a stub.</summary>
    public const int MaximumStubQuarters = 3;

    /// <summary>Computes the aggregates and the per-method coverage.</summary>
    /// <param name="periods">Recorded statement periods, in any order.</param>
    /// <param name="bars">Recorded sessions, in any order.</param>
    /// <returns>The aggregates with their basis, and one coverage row per method.</returns>
    public static ValuationAggregates Compute(
        IReadOnlyCollection<ValuationStatementPeriod> periods,
        IReadOnlyCollection<ValuationBar> bars)
    {
        ArgumentNullException.ThrowIfNull(periods);
        ArgumentNullException.ThrowIfNull(bars);

        var ordered = periods.OrderBy(period => period.PeriodEndDate).ToArray();
        var quarters = ordered.Where(period => IsQuarter(period.FiscalQuarter)).ToArray();
        var annuals = ordered.Where(period => IsAnnual(period.FiscalQuarter)).ToArray();

        decimal? revenue = null;
        decimal? netIncome = null;
        decimal? eps = null;
        decimal? freeCashFlow = null;
        var basis = NoBasis;
        string? absence = null;

        if (TrySelectTrailingQuarters(quarters, out var window))
        {
            revenue = window.Sum(period => period.Revenue);
            netIncome = window.Sum(period => period.NetIncome);
            eps = window.Sum(period => period.Eps);
            freeCashFlow = window.Sum(period => period.FreeCashFlow);
            basis = FourQuarterBasis;
        }
        else if (TrySelectStub(annuals, quarters, out var contributions))
        {
            revenue = contributions.Sum(part => part.Sign * part.Period.Revenue);
            netIncome = contributions.Sum(part => part.Sign * part.Period.NetIncome);
            eps = contributions.Sum(part => part.Sign * part.Period.Eps);
            freeCashFlow = contributions.Sum(part => part.Sign * part.Period.FreeCashFlow);
            basis = StubBasis;
        }
        else if (ordered.Length > 0 && IsAnnual(ordered[^1].FiscalQuarter))
        {
            var annual = ordered[^1];
            revenue = annual.Revenue;
            netIncome = annual.NetIncome;
            eps = annual.Eps;
            freeCashFlow = annual.FreeCashFlow;
            basis = AnnualBasis;
        }
        else
        {
            absence = string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"The record holds {ordered.Length} statement period(s), {quarters.Length} of them quarterly: four consecutive quarters, a fiscal year with the quarters that follow it, or a latest annual period are required for a trailing-twelve-month figure.");
        }

        var lastBars = bars.OrderBy(bar => bar.TradingDate).ToArray();
        var lastSession = lastBars.Length == 0 ? (DateTime?)null : lastBars[^1].TradingDate;
        var lastClose = lastBars.Length == 0 ? (decimal?)null : lastBars[^1].Close;

        decimal? dividends = null;

        if (lastSession is { } session)
        {
            var from = session.AddDays(-DividendWindowDays);
            var recorded = lastBars
                .Where(bar => bar.TradingDate > from && bar.Dividend > 0m)
                .Sum(bar => bar.Dividend);

            if (recorded > 0m)
            {
                dividends = recorded;
            }
        }

        decimal? shares = null;

        if (netIncome is > 0m && eps is > 0m)
        {
            shares = netIncome.Value / eps.Value;
        }

        return new ValuationAggregates(
            revenue,
            netIncome,
            eps,
            freeCashFlow,
            dividends,
            shares,
            lastClose,
            lastSession,
            ordered.Length == 0 ? null : ordered[^1].PeriodEndDate,
            ordered.Length,
            quarters.Length,
            basis,
            absence);
    }

    /// <summary>Whether a recorded fiscal label marks a quarter rather than an annual period.</summary>
    /// <param name="fiscalQuarter">Recorded label.</param>
    /// <returns><c>true</c> for <c>Q1</c>…<c>Q4</c>.</returns>
    public static bool IsQuarter(string? fiscalQuarter) =>
        fiscalQuarter is { Length: 2 } &&
        (fiscalQuarter[0] is 'Q' or 'q') &&
        fiscalQuarter[1] is >= '1' and <= '4';

    /// <summary>Whether a recorded fiscal label marks an annual period.</summary>
    /// <param name="fiscalQuarter">Recorded label.</param>
    /// <returns><c>true</c> for <c>FY</c>.</returns>
    public static bool IsAnnual(string? fiscalQuarter) =>
        string.Equals(fiscalQuarter, AnnualLabel, StringComparison.OrdinalIgnoreCase);

    private static bool TrySelectTrailingQuarters(
        IReadOnlyList<ValuationStatementPeriod> quarters,
        out ValuationStatementPeriod[] window)
    {
        window = [];

        if (quarters.Count < TrailingQuarterCount)
        {
            return false;
        }

        var candidate = quarters.Skip(quarters.Count - TrailingQuarterCount).ToArray();

        for (var index = 1; index < candidate.Length; index++)
        {
            var gap = (candidate[index].PeriodEndDate - candidate[index - 1].PeriodEndDate).TotalDays;

            if (gap < MinimumQuarterGapDays || gap > MaximumQuarterGapDays)
            {
                return false;
            }
        }

        window = candidate;
        return true;
    }

    /// <summary>
    /// Builds a trailing twelve months from a fiscal year plus the quarters filed after it, the way a filer's record
    /// actually looks: a 10-K reports the year, not a fourth quarter, so the four most recent quarterly rows are the
    /// first, second and third quarter of one year and the first quarter of the next.
    /// </summary>
    /// <remarks>
    /// The arithmetic is the recorded one: <c>year + quarters so far − the same quarters a year earlier</c>. Every term is
    /// a recorded period, the prior-year match is exact on the fiscal label within
    /// <see cref="PriorYearToleranceDays"/>, and a missing prior-year quarter refuses the whole construction rather than
    /// producing an approximate twelve months.
    /// </remarks>
    private static bool TrySelectStub(
        IReadOnlyList<ValuationStatementPeriod> annuals,
        IReadOnlyList<ValuationStatementPeriod> quarters,
        out List<(ValuationStatementPeriod Period, int Sign)> contributions)
    {
        contributions = [];

        if (annuals.Count == 0)
        {
            return false;
        }

        var annual = annuals[^1];
        var stub = quarters
            .Where(quarter => quarter.PeriodEndDate > annual.PeriodEndDate)
            .OrderBy(quarter => quarter.PeriodEndDate)
            .ToArray();

        if (stub.Length is 0 or > MaximumStubQuarters)
        {
            return false;
        }

        var previousEnd = annual.PeriodEndDate;

        foreach (var quarter in stub)
        {
            var gap = (quarter.PeriodEndDate - previousEnd).TotalDays;

            if (gap < MinimumQuarterGapDays || gap > MaximumQuarterGapDays)
            {
                return false;
            }

            previousEnd = quarter.PeriodEndDate;
        }

        contributions.Add((annual, 1));

        foreach (var quarter in stub)
        {
            var prior = quarters
                .Where(candidate =>
                    candidate.PeriodEndDate < annual.PeriodEndDate &&
                    string.Equals(candidate.FiscalQuarter, quarter.FiscalQuarter, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs((candidate.PeriodEndDate - quarter.PeriodEndDate.AddDays(-365)).TotalDays) <= PriorYearToleranceDays)
                .OrderBy(candidate => Math.Abs((candidate.PeriodEndDate - quarter.PeriodEndDate.AddDays(-365)).TotalDays))
                .FirstOrDefault();

            if (prior == default)
            {
                contributions.Clear();
                return false;
            }

            contributions.Add((quarter, 1));
            contributions.Add((prior, -1));
        }

        return true;
    }
}
