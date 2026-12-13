namespace PIQ.Domain.Analytics;

/// <summary>
/// One recorded statement period as a valuation reads it (<c>WAVE-4.1</c>, PIQ 09 §3.1; extended by <c>WAVE-4.2</c>).
/// </summary>
/// <remarks>
/// The canonical series mixes annual and quarterly periods — the SEC reader writes one row per period end from whatever
/// 10-K and 10-Q facts the payload carries — so a trailing-twelve-month figure may only be summed over an identified
/// run of quarters (<c>DEC-042</c>'s posture: an unprovable aggregate is absent, never approximate). The balance-sheet
/// facts are <em>stocks</em>: they are read from the latest period as recorded, never summed (<c>WI-0242</c>).
/// </remarks>
/// <param name="PeriodEndDate">Last day of the reporting period.</param>
/// <param name="FiscalQuarter">Recorded fiscal label; <c>FY</c> marks an annual period.</param>
/// <param name="Revenue">Revenue recorded for the period.</param>
/// <param name="NetIncome">Net income recorded for the period.</param>
/// <param name="Eps">Earnings per share recorded for the period.</param>
/// <param name="FreeCashFlow">Free cash flow recorded for the period.</param>
/// <param name="OperatingIncome">Operating income recorded for the period, or <c>null</c> when the filing omits it.</param>
/// <param name="DepreciationAndAmortization">Depreciation and amortisation for the period, or <c>null</c>.</param>
/// <param name="TotalAssets">Total assets at the period end, or <c>null</c>.</param>
/// <param name="TotalLiabilities">Total liabilities at the period end, or <c>null</c>.</param>
/// <param name="TotalDebt">Total debt at the period end, or <c>null</c>.</param>
/// <param name="CashAndEquivalents">Cash and equivalents at the period end, or <c>null</c>.</param>
/// <param name="SharesOutstanding">Shares outstanding at the period end, or <c>null</c>.</param>
/// <param name="DividendsPerShare">Dividends declared per share for the period, or <c>null</c>.</param>
public readonly record struct ValuationStatementPeriod(
    DateTime PeriodEndDate,
    string FiscalQuarter,
    decimal Revenue,
    decimal NetIncome,
    decimal Eps,
    decimal FreeCashFlow,
    decimal? OperatingIncome = null,
    decimal? DepreciationAndAmortization = null,
    decimal? TotalAssets = null,
    decimal? TotalLiabilities = null,
    decimal? TotalDebt = null,
    decimal? CashAndEquivalents = null,
    decimal? SharesOutstanding = null,
    decimal? DividendsPerShare = null);

/// <summary>
/// One recorded session as a valuation reads it (<c>WAVE-4.1</c>): the close the methods price against and the dividend
/// the ingestion path recorded for that session, when it recorded one.
/// </summary>
/// <param name="TradingDate">Session the bar belongs to.</param>
/// <param name="Close">Recorded closing price.</param>
/// <param name="Dividend">Dividend per share recorded for the session; zero when none was recorded.</param>
public readonly record struct ValuationBar(DateTime TradingDate, decimal Close, decimal Dividend);

/// <summary>
/// The balance-sheet facts a valuation reads as <em>stocks</em> (<c>WI-0242</c>): each is the value the latest recorded
/// period carries, not a sum over periods, because a balance sheet is a position at an instant.
/// </summary>
/// <param name="TotalAssets">Total assets at the latest period end, or <c>null</c> when the filing omits it.</param>
/// <param name="TotalLiabilities">Total liabilities at the latest period end, or <c>null</c>.</param>
/// <param name="TotalDebt">Total debt at the latest period end, or <c>null</c>.</param>
/// <param name="CashAndEquivalents">Cash and equivalents at the latest period end, or <c>null</c>.</param>
/// <param name="SharesOutstanding">Shares outstanding at the latest period end, or <c>null</c>.</param>
/// <param name="AsOf">The period end these facts describe.</param>
public sealed record ValuationStockFacts(
    decimal? TotalAssets,
    decimal? TotalLiabilities,
    decimal? TotalDebt,
    decimal? CashAndEquivalents,
    decimal? SharesOutstanding,
    DateTime? AsOf);

/// <summary>
/// The trailing-twelve-month aggregates and the price the valuation methods read (<c>WAVE-4.1</c>, extended by
/// <c>WI-0242</c>), with the basis that produced them and the reason when they could not be produced.
/// </summary>
/// <remarks>
/// Every member is nullable for one reason: an absent figure is a fact about the record, and a zero would claim a filed
/// zero the record cannot prove (<c>DEC-042</c>). <see cref="Basis"/> and <see cref="Absence"/> travel with the numbers so
/// a reader can see which statement run the aggregate came from without re-deriving it, and
/// <see cref="SharesSource"/> / <see cref="DividendsSource"/> say which of two recorded sources won.
/// </remarks>
/// <param name="Revenue">Trailing-twelve-month revenue, when the record supports one.</param>
/// <param name="NetIncome">Trailing-twelve-month net income, when the record supports one.</param>
/// <param name="Eps">Trailing-twelve-month earnings per share, when the record supports one.</param>
/// <param name="FreeCashFlow">Trailing-twelve-month free cash flow, when the record supports one.</param>
/// <param name="OperatingIncome">Trailing-twelve-month operating income, when the record supports one.</param>
/// <param name="DepreciationAndAmortization">Trailing-twelve-month depreciation and amortisation, when recorded.</param>
/// <param name="DividendsPerShare">Dividends recorded per share over the trailing twelve months, from the better source.</param>
/// <param name="DividendsSource">Which source the dividend figure came from, or <c>null</c> when none recorded it.</param>
/// <param name="SharesOutstanding">The share count the per-share arithmetic divides by, from the better source.</param>
/// <param name="SharesSource">Which source the share count came from, or <c>null</c> when the record holds neither.</param>
/// <param name="LastClose">Close of the most recent recorded session.</param>
/// <param name="LastSession">Most recent recorded session, when bars are recorded.</param>
/// <param name="LastPeriodEnd">End of the most recent recorded statement period.</param>
/// <param name="PeriodsRead">Statement periods the aggregate read.</param>
/// <param name="QuarterlyPeriods">How many of them carry a quarterly fiscal label.</param>
/// <param name="Basis">How the trailing-twelve-month figure was produced, or why it was not.</param>
/// <param name="Absence">The reason no trailing-twelve-month figure exists, or <c>null</c> when one does.</param>
/// <param name="Stocks">The balance-sheet facts the latest period carries, or <c>null</c> when it carries none.</param>
public sealed record ValuationAggregates(
    decimal? Revenue,
    decimal? NetIncome,
    decimal? Eps,
    decimal? FreeCashFlow,
    decimal? OperatingIncome,
    decimal? DepreciationAndAmortization,
    decimal? DividendsPerShare,
    string? DividendsSource,
    decimal? SharesOutstanding,
    string? SharesSource,
    decimal? LastClose,
    DateTime? LastSession,
    DateTime? LastPeriodEnd,
    int PeriodsRead,
    int QuarterlyPeriods,
    string Basis,
    string? Absence,
    ValuationStockFacts? Stocks)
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
/// The platform's trailing-twelve-month and per-share arithmetic over recorded statements and bars (<c>WAVE-4.1</c>, PIQ 09
/// §3.1). Pure: no clock, no I/O and no rounding before the boundary.
/// </summary>
/// <remarks>
/// The one rule this type exists to enforce is that a trailing-twelve-month figure is a sum over an <em>identified</em>
/// run of four consecutive quarters, the latest fiscal year rolled forward, or the latest annual period when that is the
/// most recent row — never "the last four rows", which would add a fiscal year to three quarters. Balance-sheet facts are
/// stocks: they are taken from the latest period, never summed (<c>WI-0242</c>).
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

    /// <summary>Source reported when the statement's own share count was used.</summary>
    public const string StatementSharesSource = "the statement's share count";

    /// <summary>Source reported when the share count was derived from net income ÷ EPS.</summary>
    public const string DerivedSharesSource = "net income ÷ earnings per share (a derivation)";

    /// <summary>Source reported when the statement's dividend line was used.</summary>
    public const string StatementDividendsSource = "the statement's dividends per share";

    /// <summary>Source reported when the recorded bar events were used.</summary>
    public const string BarDividendsSource = "the dividends recorded against the bars";

    /// <summary>Computes the aggregates and the per-method coverage.</summary>
    /// <param name="periods">Recorded statement periods, in any order.</param>
    /// <param name="bars">Recorded sessions, in any order.</param>
    /// <returns>The aggregates with their basis, and one coverage row per method.</returns>
    /// <param name="depositaryRatio">
    /// Shares of the underlying that one traded depositary receipt represents, when the security trades as one
    /// (<c>WI-0278</c>). A foreign private issuer reports <em>common</em> shares while its US line prices an ADR, so the
    /// count must be divided by this before it meets a price. Absent means the security trades its own shares.
    /// </param>
    /// <param name="depositarySource">Where the ratio came from, carried into the share source so a reader can check it.</param>
    public static ValuationAggregates Compute(
        IReadOnlyCollection<ValuationStatementPeriod> periods,
        IReadOnlyCollection<ValuationBar> bars,
        decimal? depositaryRatio = null,
        string? depositarySource = null)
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
        decimal? operatingIncome = null;
        decimal? depreciation = null;
        decimal? statementDividends = null;
        var basis = NoBasis;
        string? absence = null;

        if (TrySelectTrailingQuarters(quarters, out var window))
        {
            var contributions = window.Select(period => (Period: period, Sign: 1)).ToArray();
            (revenue, netIncome, eps, freeCashFlow, operatingIncome, depreciation, statementDividends) =
                SumFlows(contributions);
            basis = FourQuarterBasis;
        }
        else if (TrySelectStub(annuals, quarters, out var contributions))
        {
            (revenue, netIncome, eps, freeCashFlow, operatingIncome, depreciation, statementDividends) =
                SumFlows(contributions);
            basis = StubBasis;
        }
        else if (ordered.Length > 0 && IsAnnual(ordered[^1].FiscalQuarter))
        {
            (revenue, netIncome, eps, freeCashFlow, operatingIncome, depreciation, statementDividends) =
                SumFlows([(ordered[^1], 1)]);
            basis = AnnualBasis;
        }
        else
        {
            absence = string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"The record holds {ordered.Length} statement period(s), {quarters.Length} of them quarterly: four consecutive quarters, a fiscal year with the quarters that follow it, or a latest annual period are required for a trailing-twelve-month figure.");
        }

        var latest = ordered.Length == 0 ? (ValuationStatementPeriod?)null : ordered[^1];

        var stocks = latest is { } stock
            ? new ValuationStockFacts(
                stock.TotalAssets,
                stock.TotalLiabilities,
                stock.TotalDebt,
                stock.CashAndEquivalents,
                stock.SharesOutstanding,
                stock.PeriodEndDate)
            : null;

        var lastBars = bars.OrderBy(bar => bar.TradingDate).ToArray();
        var lastSession = lastBars.Length == 0 ? (DateTime?)null : lastBars[^1].TradingDate;
        var lastClose = lastBars.Length == 0 ? (decimal?)null : lastBars[^1].Close;

        decimal? barDividends = null;

        if (lastSession is { } session)
        {
            var from = session.AddDays(-DividendWindowDays);
            var recorded = lastBars
                .Where(bar => bar.TradingDate > from && bar.Dividend > 0m)
                .Sum(bar => bar.Dividend);

            if (recorded > 0m)
            {
                barDividends = recorded;
            }
        }

        // Two recorded sources, one answer: the statement's own line wins because it is the filed figure; the bar events
        // are the fallback and are a fact too. Whichever won, the payload says which.
        var (dividends, dividendsSource) = statementDividends is > 0m
            ? (statementDividends, StatementDividendsSource)
            : barDividends is > 0m
                ? (barDividends, BarDividendsSource)
                : ((decimal?)null, (string?)null);

        // A filed share count beats the net-income ÷ EPS derivation; when neither exists there is no per-share answer.
        var statementShares = stocks?.SharesOutstanding;
        var (shares, sharesSource) = statementShares is > 0m
            ? (statementShares, StatementSharesSource)
            : netIncome is > 0m && eps is > 0m
                ? (netIncome.Value / eps.Value, DerivedSharesSource)
                : ((decimal?)null, (string?)null);

        // A depositary receipt prices a bundle of the underlying's shares, so a count reported in common shares has to be
        // divided before it meets that price (WI-0278). Without the ratio the platform serves no market capitalisation at
        // all: a figure five times too large is worse than an absence.
        if (shares is > 0m && depositaryRatio is > 0m)
        {
            shares /= depositaryRatio.Value;
            sharesSource = $"{sharesSource} ÷ the recorded depositary ratio of {depositaryRatio.Value:0.####} " +
                           $"share(s) per receipt{(string.IsNullOrWhiteSpace(depositarySource) ? string.Empty : $" ({depositarySource})")}";
        }

        return new ValuationAggregates(
            revenue,
            netIncome,
            eps,
            freeCashFlow,
            operatingIncome,
            depreciation,
            dividends,
            dividendsSource,
            shares,
            sharesSource,
            lastClose,
            lastSession,
            latest?.PeriodEndDate,
            ordered.Length,
            quarters.Length,
            basis,
            absence,
            stocks);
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

    /// <summary>
    /// Sums the period flows over an identified contribution set. A flow with a gap stays <c>null</c> rather than being
    /// totalled from the periods that happen to carry it.
    /// </summary>
    private static (decimal? Revenue, decimal? NetIncome, decimal? Eps, decimal? FreeCashFlow, decimal? OperatingIncome,
        decimal? Depreciation, decimal? Dividends) SumFlows(
        IReadOnlyCollection<(ValuationStatementPeriod Period, int Sign)> contributions)
    {
        if (contributions.Count == 0)
        {
            return (null, null, null, null, null, null, null);
        }

        decimal? revenue = 0m;
        decimal? netIncome = 0m;
        decimal? eps = 0m;
        decimal? freeCashFlow = 0m;
        decimal? operatingIncome = 0m;
        decimal? depreciation = 0m;
        decimal? dividends = 0m;

        foreach (var (period, sign) in contributions)
        {
            revenue += sign * period.Revenue;
            netIncome += sign * period.NetIncome;
            eps += sign * period.Eps;
            freeCashFlow += sign * period.FreeCashFlow;
            operatingIncome = Add(operatingIncome, period.OperatingIncome, sign);
            depreciation = Add(depreciation, period.DepreciationAndAmortization, sign);
            dividends = Add(dividends, period.DividendsPerShare, sign);
        }

        return (revenue, netIncome, eps, freeCashFlow, operatingIncome, depreciation, dividends);
    }

    /// <summary>
    /// Adds one period's optional flow to a running total. A gap anywhere in the identified run leaves the total
    /// <c>null</c>: a sum over the periods that happen to carry the fact would be a different measure.
    /// </summary>
    private static decimal? Add(decimal? total, decimal? value, int sign) =>
        total is null || value is null ? null : total.Value + (sign * value.Value);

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
