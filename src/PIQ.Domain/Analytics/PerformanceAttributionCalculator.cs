using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>How the position behind an opportunity is built, which decides where its return comes from.</summary>
public enum PositionStrategy
{
    /// <summary>Shares only: the return is the change in price plus any dividend the shares paid.</summary>
    Equity = 0,

    /// <summary>Shares held with call premium written against them: adds premium income to the return.</summary>
    CoveredCall = 1,

    /// <summary>Cash reserved to buy shares on assignment, with put premium written: premium income only.</summary>
    CashSecuredPut = 2,
}

/// <summary>
/// The decomposition of one position's return into the sources that produced it (WI-0027). Each source carries
/// its own number because the platform's job is to explain where a return came from, not merely to report one: a
/// covered call carried by premium is a different recorded fact from one carried by the stock, and only separate
/// components let a single driver be examined rather than an unexplained total (<c>AGENTS.md</c> §2,
/// "Analytics determine facts").
/// </summary>
/// <param name="Strategy">How the position is built, resolved from the recorded contracts.</param>
/// <param name="IsAttributable">Whether the recorded history was long enough to attribute a return at all.</param>
/// <param name="CapitalGainReturn">Return from price change, in percent of the entry price.</param>
/// <param name="PremiumIncomeReturn">Return from option premium written, in percent of the entry price.</param>
/// <param name="DividendReturn">Return from dividends paid inside the window, in percent of the entry price.</param>
/// <param name="TotalReturn">The three components summed, in percent of the entry price.</param>
/// <param name="SharpeRatio">Annualised risk-adjusted efficiency, or <c>null</c> when the recorded series cannot define one.</param>
/// <param name="MaxDrawdown">Largest peak-to-trough decline of the window, as a positive percent.</param>
/// <param name="Rationale">Explanation produced by the same function that produced the numbers.</param>
/// <param name="Evidence">The recorded inputs the attribution was derived from, one line each.</param>
public sealed record PerformanceAttributionResult(
    PositionStrategy Strategy,
    bool IsAttributable,
    decimal CapitalGainReturn,
    decimal PremiumIncomeReturn,
    decimal DividendReturn,
    decimal TotalReturn,
    decimal? SharpeRatio,
    decimal MaxDrawdown,
    string Rationale,
    IReadOnlyList<string> Evidence)
{
    /// <summary>Whether the components add up to the total (they do by construction; the property proves it).</summary>
    public bool ComponentsReconcile =>
        Math.Abs(TotalReturn - (CapitalGainReturn + PremiumIncomeReturn + DividendReturn))
        <= PerformanceAttributionCalculator.ReconciliationTolerancePercent;
}

/// <summary>
/// Decomposes the return of a position recorded as daily bars and option contracts into capital gain, option
/// premium and dividend income (WI-0027). The three sources are computed independently and then summed, so the
/// parts always add to the total and a driver can be examined on its own.
/// </summary>
/// <remarks>
/// <para>
/// Everything is derived from the recorded <see cref="TradeBar"/> and <see cref="OptionContract"/> rows and
/// nothing else: no provider, no clock, no database. When the history is too short to carry a return, the result
/// is <see cref="PerformanceAttributionResult.IsAttributable"/> <c>false</c> with no numbers at all — a window
/// nobody recorded is not a flat one, and inventing a zero would be the narration the platform forbids.
/// </para>
/// <para>
/// The window is read from <see cref="TradeBar.Close"/>, never from <see cref="TradeBar.AdjustedClose"/>. The
/// adjusted close folds dividends back into the price, so using it would count the dividend twice: once inside
/// the capital gain and again as the separately recorded dividend component. The recorded split ratio is
/// likewise not applied here; a split is a change in the units a price is quoted in, not a return.
/// </para>
/// </remarks>
public static class PerformanceAttributionCalculator
{
    /// <summary>
    /// Sessions a year is treated as having when the daily returns are annualised: the count the recorded daily
    /// bars are drawn from, so a Sharpe computed here matches one computed from the same history elsewhere.
    /// </summary>
    public const int TradingDaysPerYear = 252;

    /// <summary>
    /// Risk-free rate the Sharpe ratio subtracts, in percent per year. Phase 1 records no risk-free series, so
    /// the platform states zero rather than inventing a funding cost it cannot evidence.
    /// </summary>
    public const decimal RiskFreeRatePercent = 0m;

    /// <summary>
    /// How far the components may drift from the total and still be called reconciled: a machine-epsilon-scale
    /// band, not a business tolerance. The components are rounded before they are summed, so the difference is
    /// exactly zero by construction; the band exists so a total that has been persisted and read back at a
    /// coarser scale is still recognised as the same decomposition.
    /// </summary>
    public const decimal ReconciliationTolerancePercent = 0.0001m;

    /// <summary>
    /// Fewest usable daily closes a return can be attributed from: an entry and an exit. Anything shorter has no
    /// price change to measure and is reported as not attributable.
    /// </summary>
    public const int MinimumBars = 2;

    /// <summary>
    /// Attributes a position's return to capital gain, option premium and dividends, and measures the risk of the
    /// price series those components were drawn from.
    /// </summary>
    /// <param name="bars">Recorded daily bars, in any order; the caller's ordering does not matter.</param>
    /// <param name="contracts">Option contracts written against the position, in any order.</param>
    /// <returns>The decomposition, the risk measures and the evidence the numbers came from.</returns>
    /// <exception cref="ArgumentNullException">A reference argument is null.</exception>
    public static PerformanceAttributionResult Compute(
        IEnumerable<TradeBar> bars,
        IEnumerable<OptionContract> contracts)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(contracts);

        var recordedContracts = contracts.ToArray();
        var strategy = ResolveStrategy(recordedContracts);

        // Ordered inside the function so a caller that streams bars newest-first, or joins two sources, cannot
        // silently invert the entry and the exit.
        var usable = bars
            .OrderBy(bar => bar.TradingDate)
            .Where(bar => bar.Close > 0m)
            .ToArray();

        if (usable.Length < MinimumBars)
        {
            return NotAttributable(strategy, usable.Length);
        }

        var entryBar = usable[0];
        var exitBar = usable[^1];
        var entryPrice = entryBar.Close;

        // Defensive: the filter above keeps only bars with a positive close, so this cannot trigger today. It is
        // kept because dividing by the entry price is the whole calculation — a zero entry would return an
        // infinity dressed as a percentage, and a later change to the filter must not be able to do that.
        if (entryPrice <= 0m)
        {
            return NotAttributable(strategy, usable.Length);
        }

        var exitPrice = exitBar.Close;

        // Price change measured between the first and the last recorded close of the window.
        var capitalGainReturn = Round((exitPrice - entryPrice) / entryPrice * 100m);

        // One listed contract covers 100 shares and is written against the 100 shares held (covered call) or the
        // cash reserved to buy them (cash-secured put), so the mid premium divided by the entry price per share
        // is the return earned on the capital that was committed for that contract. Contracts quoted at or below
        // zero have no premium to earn and are dropped rather than counted as a zero.
        var premiumPerShare = 0m;
        var premiumReturn = 0m;
        var premiumContractCount = 0;

        foreach (var contract in recordedContracts)
        {
            var premium = (contract.Bid + contract.Ask) / 2m;
            if (premium <= 0m)
            {
                continue;
            }

            premiumPerShare += premium;
            premiumReturn += premium / entryPrice * 100m;
            premiumContractCount++;
        }

        premiumReturn = Round(premiumReturn);

        // Dividends recorded inside the window, against the same committed capital as the price change.
        var dividendPerShare = 0m;
        foreach (var bar in usable)
        {
            dividendPerShare += bar.Dividend;
        }

        var dividendReturn = Round(dividendPerShare / entryPrice * 100m);

        // Sum of the already-rounded components: the parts therefore add to the total exactly, and no fourth
        // rounding step can make the decomposition disagree with itself.
        var totalReturn = capitalGainReturn + premiumReturn + dividendReturn;
        var maxDrawdown = ComputeMaxDrawdown(usable);
        var sharpeRatio = ComputeSharpeRatio(usable);

        return new PerformanceAttributionResult(
            Strategy: strategy,
            IsAttributable: true,
            CapitalGainReturn: capitalGainReturn,
            PremiumIncomeReturn: premiumReturn,
            DividendReturn: dividendReturn,
            TotalReturn: totalReturn,
            SharpeRatio: sharpeRatio,
            MaxDrawdown: maxDrawdown,
            Rationale: BuildRationale(strategy, entryBar.TradingDate, exitBar.TradingDate, usable.Length),
            Evidence: BuildEvidence(entryBar, exitBar, usable.Length, premiumContractCount, premiumPerShare, dividendPerShare));
    }

    /// <summary>
    /// Resolves how the position is built from the recorded contracts: a call means shares are held under a
    /// covered call, a put means cash is reserved for a cash-secured put, and no contract means a plain equity
    /// position. When both appear the call wins, because shares that back a written call decide where the return
    /// comes from. The option type is compared case-insensitively and ordinally, so a provider that writes
    /// <c>call</c> is not silently treated as an unclassified position.
    /// </summary>
    private static PositionStrategy ResolveStrategy(IReadOnlyList<OptionContract> contracts)
    {
        var hasCall = false;
        var hasPut = false;

        foreach (var contract in contracts)
        {
            if (string.Equals(contract.OptionType, "Call", StringComparison.OrdinalIgnoreCase))
            {
                hasCall = true;
            }
            else if (string.Equals(contract.OptionType, "Put", StringComparison.OrdinalIgnoreCase))
            {
                hasPut = true;
            }
        }

        if (hasCall)
        {
            return PositionStrategy.CoveredCall;
        }

        return hasPut ? PositionStrategy.CashSecuredPut : PositionStrategy.Equity;
    }

    /// <summary>
    /// Largest peak-to-trough decline of the close series, as a positive percent: each close is compared with the
    /// highest close seen before it. A series that only rises has no drawdown, which is reported as zero.
    /// </summary>
    private static decimal ComputeMaxDrawdown(IReadOnlyList<TradeBar> usable)
    {
        var peak = usable[0].Close;
        var worst = 0m;

        foreach (var bar in usable)
        {
            if (bar.Close > peak)
            {
                peak = bar.Close;
            }

            var decline = (peak - bar.Close) / peak * 100m;
            if (decline > worst)
            {
                worst = decline;
            }
        }

        return Round(worst);
    }

    /// <summary>
    /// Annualised Sharpe ratio of the daily returns between consecutive usable closes: the mean return above the
    /// risk-free rate divided by the population standard deviation of those returns, scaled by the square root of
    /// <see cref="TradingDaysPerYear"/>. Fewer than two returns, or a standard deviation of zero, makes the ratio
    /// undefined rather than infinite — a perfectly flat series has no risk to adjust for, so the honest answer is
    /// <c>null</c> and the caller keeps whatever it had recorded.
    /// </summary>
    private static decimal? ComputeSharpeRatio(IReadOnlyList<TradeBar> usable)
    {
        var returns = new double[usable.Count - 1];

        for (var index = 1; index < usable.Count; index++)
        {
            var previous = (double)usable[index - 1].Close;
            var current = (double)usable[index].Close;
            returns[index - 1] = (current - previous) / previous;
        }

        if (returns.Length < 2)
        {
            return null;
        }

        var mean = 0d;
        foreach (var value in returns)
        {
            mean += value;
        }

        mean /= returns.Length;

        var squaredDeviations = 0d;
        foreach (var value in returns)
        {
            squaredDeviations += (value - mean) * (value - mean);
        }

        var deviation = Math.Sqrt(squaredDeviations / returns.Length);
        if (deviation == 0d)
        {
            return null;
        }

        var excessMean = mean - (double)(RiskFreeRatePercent / 100m / TradingDaysPerYear);
        var ratio = (decimal)(excessMean / deviation * Math.Sqrt(TradingDaysPerYear));

        return Round(ratio);
    }

    /// <summary>
    /// The decomposition a history too short to carry a return produces: no numbers, one line naming what was
    /// missing, and the strategy the recorded contracts still describe.
    /// </summary>
    private static PerformanceAttributionResult NotAttributable(PositionStrategy strategy, int usableBars)
    {
        var missing = usableBars == 0
            ? "missing: no bar with a positive close was recorded"
            : string.Format(
                CultureInfo.InvariantCulture,
                "missing: {0} usable daily close(s), fewer than the {1} a price return needs",
                usableBars,
                MinimumBars);

        return new PerformanceAttributionResult(
            Strategy: strategy,
            IsAttributable: false,
            CapitalGainReturn: 0m,
            PremiumIncomeReturn: 0m,
            DividendReturn: 0m,
            TotalReturn: 0m,
            SharpeRatio: null,
            MaxDrawdown: 0m,
            Rationale: string.Format(
                CultureInfo.InvariantCulture,
                "The recorded history cannot be attributed: {0}. No return is reported rather than a zero the platform would then be asked to explain.",
                missing),
            Evidence: [missing]);
    }

    /// <summary>One or two sentences naming the strategy, the window and why the parts are recorded apart.</summary>
    private static string BuildRationale(
        PositionStrategy strategy,
        DateTime firstTradingDate,
        DateTime lastTradingDate,
        int bars)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} position over the recorded window {1} → {2} ({3} bars). Capital gain, option premium and dividend income are recorded as separate components, so an individual driver can be examined rather than only the total return.",
            Describe(strategy),
            Format(firstTradingDate),
            Format(lastTradingDate),
            bars);
    }

    /// <summary>The inputs the numbers were derived from, one invariant-culture line each.</summary>
    private static IReadOnlyList<string> BuildEvidence(
        TradeBar entryBar,
        TradeBar exitBar,
        int bars,
        int premiumContractCount,
        decimal premiumPerShare,
        decimal dividendPerShare) =>
        [
            string.Format(
                CultureInfo.InvariantCulture,
                "window {0} → {1}, {2} bars",
                Format(entryBar.TradingDate),
                Format(exitBar.TradingDate),
                bars),
            string.Format(
                CultureInfo.InvariantCulture,
                "entry {0}, exit {1}",
                Format(entryBar.Close),
                Format(exitBar.Close)),
            string.Format(
                CultureInfo.InvariantCulture,
                "{0} contract(s), premium per share {1}",
                premiumContractCount,
                Format(premiumPerShare)),
            string.Format(
                CultureInfo.InvariantCulture,
                "dividends {0} per share",
                Format(dividendPerShare)),
        ];

    /// <summary>Readable name of a strategy, used in the rationale the caller reads.</summary>
    private static string Describe(PositionStrategy strategy) => strategy switch
    {
        PositionStrategy.CoveredCall => "Covered-call",
        PositionStrategy.CashSecuredPut => "Cash-secured-put",
        _ => "Equity",
    };

    /// <summary>Rounds a percentage to two decimals, as every persisted percentage in the platform is rounded.</summary>
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Formats a money amount for an evidence line, invariant culture.</summary>
    private static string Format(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Formats a trading date for an evidence line and the rationale, invariant culture.</summary>
    private static string Format(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
