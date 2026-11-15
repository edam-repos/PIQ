using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0027's acceptance criteria: a position's return is decomposed into capital gain, option premium and
/// dividend income that add up to the total; the strategy is read from the recorded contracts; and a history too
/// short to carry a return is reported as not attributable instead of as a flat one.
/// </summary>
public sealed class PerformanceAttributionCalculatorTests
{
    [Fact]
    public void CoveredCall_DecomposesIntoCapitalPremiumAndDividend()
    {
        // entry 100.00 → exit 112.00 = +12.00%; premium mid 2.50 = +2.50%; dividends 0.60 + 0.60 = 1.20 = +1.20%.
        var bars = new[]
        {
            Bar(2025, 1, 2, 100m),
            Bar(2025, 6, 30, 106m, dividend: 0.60m),
            Bar(2025, 12, 31, 112m, dividend: 0.60m),
        };
        var contracts = new[] { Contract("Call", bid: 2.00m, ask: 3.00m) };

        var result = PerformanceAttributionCalculator.Compute(bars, contracts);

        Assert.True(result.IsAttributable);
        Assert.Equal(PositionStrategy.CoveredCall, result.Strategy);
        Assert.Equal(12.00m, result.CapitalGainReturn, 2);
        Assert.Equal(2.50m, result.PremiumIncomeReturn, 2);
        Assert.Equal(1.20m, result.DividendReturn, 2);
        Assert.Equal(15.70m, result.TotalReturn, 2);
        Assert.Equal(12.00m + 2.50m + 1.20m, result.TotalReturn, 2);
        Assert.Equal(0.00m, result.MaxDrawdown, 2);
        Assert.True(result.ComponentsReconcile);

        Assert.Equal(4, result.Evidence.Count);
        Assert.Contains("window 2025-01-02 → 2025-12-31, 3 bars", result.Evidence);
        Assert.Contains("entry 100.00, exit 112.00", result.Evidence);
        Assert.Contains("1 contract(s), premium per share 2.50", result.Evidence);
        Assert.Contains("dividends 1.20 per share", result.Evidence);
        Assert.Contains("Covered-call position", result.Rationale);
    }

    [Fact]
    public void CashSecuredPut_AttributesPremiumSeparatelyFromThePriceChange()
    {
        // entry 50.00 → exit 48.00 = -4.00%; premium mid 1.25 = +2.50%; no dividend.
        var bars = new[] { Bar(2025, 3, 3, 50m), Bar(2025, 4, 1, 48m) };
        var contracts = new[] { Contract("Put", bid: 1.00m, ask: 1.50m) };

        var result = PerformanceAttributionCalculator.Compute(bars, contracts);

        Assert.Equal(PositionStrategy.CashSecuredPut, result.Strategy);
        Assert.Equal(-4.00m, result.CapitalGainReturn, 2);
        Assert.Equal(2.50m, result.PremiumIncomeReturn, 2);
        Assert.Equal(0.00m, result.DividendReturn, 2);
        Assert.Equal(-1.50m, result.TotalReturn, 2);
        Assert.Equal(4.00m, result.MaxDrawdown, 2);
        Assert.True(result.ComponentsReconcile);
        Assert.Contains("Cash-secured-put position", result.Rationale);

        // Two closes give one daily return, so no risk-adjusted ratio can be formed at all.
        Assert.Null(result.SharpeRatio);
    }

    [Fact]
    public void EquityWithDividendsOnly_IsAllDividendReturn()
    {
        var bars = new[] { Bar(2025, 1, 2, 100m, dividend: 0.50m), Bar(2025, 7, 1, 100m, dividend: 0.50m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.Equal(PositionStrategy.Equity, result.Strategy);
        Assert.Equal(0.00m, result.CapitalGainReturn, 2);
        Assert.Equal(0.00m, result.PremiumIncomeReturn, 2);
        Assert.Equal(1.00m, result.DividendReturn, 2);
        Assert.Equal(1.00m, result.TotalReturn, 2);
        Assert.Equal(0.00m, result.MaxDrawdown, 2);
        Assert.True(result.ComponentsReconcile);
        Assert.Contains("Equity position", result.Rationale);
    }

    [Fact]
    public void ExitBelowEntry_ReportsANegativeCapitalGainAndStillReconciles()
    {
        // entry 200.00 → exit 170.00 = -15.00%; dividend 2.00 = +1.00%.
        var bars = new[] { Bar(2025, 2, 3, 200m), Bar(2025, 11, 14, 170m, dividend: 2.00m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.Equal(-15.00m, result.CapitalGainReturn, 2);
        Assert.Equal(1.00m, result.DividendReturn, 2);
        Assert.Equal(-14.00m, result.TotalReturn, 2);
        Assert.True(result.ComponentsReconcile);
        Assert.Equal(15.00m, result.MaxDrawdown, 2);
    }

    [Fact]
    public void InputOrderDoesNotChangeTheAttribution()
    {
        var ordered = new[]
        {
            Bar(2025, 1, 2, 100m),
            Bar(2025, 6, 30, 106m, dividend: 0.60m),
            Bar(2025, 12, 31, 112m, dividend: 0.60m),
        };
        var shuffled = new[] { ordered[2], ordered[0], ordered[1] };

        var orderedContracts = new[]
        {
            Contract("Call", bid: 2.00m, ask: 3.00m),
            Contract("Call", bid: 1.00m, ask: 1.00m),
        };
        var shuffledContracts = new[] { orderedContracts[1], orderedContracts[0] };

        var expected = PerformanceAttributionCalculator.Compute(ordered, orderedContracts);
        var actual = PerformanceAttributionCalculator.Compute(shuffled, shuffledContracts);

        Assert.Equal(expected.Strategy, actual.Strategy);
        Assert.Equal(expected.IsAttributable, actual.IsAttributable);
        Assert.Equal(expected.CapitalGainReturn, actual.CapitalGainReturn, 2);
        Assert.Equal(expected.PremiumIncomeReturn, actual.PremiumIncomeReturn, 2);
        Assert.Equal(expected.DividendReturn, actual.DividendReturn, 2);
        Assert.Equal(expected.TotalReturn, actual.TotalReturn, 2);
        Assert.Equal(expected.SharpeRatio, actual.SharpeRatio);
        Assert.Equal(expected.MaxDrawdown, actual.MaxDrawdown, 2);
        Assert.Equal(expected.Rationale, actual.Rationale);
        Assert.Equal(expected.Evidence, actual.Evidence);
        Assert.True(actual.ComponentsReconcile);
    }

    [Fact]
    public void HistoryShorterThanTheMinimum_IsNotAttributableAndCarriesNoNumbers()
    {
        // The leading bar has no usable close and is skipped; only one price is left, which cannot carry a return.
        var bars = new[] { Bar(2025, 1, 2, 0m), Bar(2025, 1, 3, 100m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.False(result.IsAttributable);
        Assert.Equal(PositionStrategy.Equity, result.Strategy);
        Assert.Equal(0m, result.CapitalGainReturn);
        Assert.Equal(0m, result.PremiumIncomeReturn);
        Assert.Equal(0m, result.DividendReturn);
        Assert.Equal(0m, result.TotalReturn);
        Assert.Null(result.SharpeRatio);
        Assert.Equal(0m, result.MaxDrawdown);
        Assert.True(result.ComponentsReconcile);
        Assert.Contains("cannot be attributed", result.Rationale);

        var evidence = Assert.Single(result.Evidence);
        Assert.Contains("missing:", evidence);
        Assert.Contains("1 usable daily close(s)", evidence);
    }

    [Fact]
    public void NoUsableBar_ReportsWhatWasMissingRatherThanAFlatReturn()
    {
        var bars = new[] { Bar(2025, 1, 2, 0m), Bar(2025, 1, 3, 0m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.False(result.IsAttributable);
        Assert.Null(result.SharpeRatio);
        Assert.Equal(0m, result.TotalReturn);
        var evidence = Assert.Single(result.Evidence);
        Assert.Contains("no bar with a positive close", evidence);
    }

    [Fact]
    public void FlatPriceSeries_HasNoSharpeRatioAndNoDrawdown()
    {
        var bars = new[] { Bar(2025, 1, 2, 100m), Bar(2025, 4, 1, 100m), Bar(2025, 7, 1, 100m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        // A standard deviation of zero makes the ratio undefined, not infinite.
        Assert.Null(result.SharpeRatio);
        Assert.Equal(0.00m, result.MaxDrawdown, 2);
        Assert.Equal(0.00m, result.TotalReturn, 2);
        Assert.True(result.ComponentsReconcile);
    }

    [Fact]
    public void PeakThenTrough_ReportsTheDeclineAsAPositivePercent()
    {
        // Peak 130.00, trough 91.00 → (130 - 91) / 130 = 30.00%.
        var bars = new[]
        {
            Bar(2025, 1, 2, 100m),
            Bar(2025, 3, 3, 130m),
            Bar(2025, 6, 2, 91m),
            Bar(2025, 12, 1, 104m),
        };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.Equal(30.00m, result.MaxDrawdown, 2);
        Assert.Equal(4.00m, result.CapitalGainReturn, 2);
        Assert.True(result.ComponentsReconcile);
    }

    [Fact]
    public void ContractsWithoutPremium_ContributeNothingToTheIncomeComponent()
    {
        // entry 40.00 → exit 44.00 = +10.00%; only the 1.00 premium is usable → +2.50%.
        var bars = new[] { Bar(2025, 5, 1, 40m), Bar(2025, 6, 2, 44m) };
        var contracts = new[]
        {
            Contract("Put", bid: 0m, ask: 0m),
            Contract("Put", bid: 1.00m, ask: 1.00m),
        };

        var result = PerformanceAttributionCalculator.Compute(bars, contracts);

        Assert.Equal(PositionStrategy.CashSecuredPut, result.Strategy);
        Assert.Equal(2.50m, result.PremiumIncomeReturn, 2);
        Assert.Equal(12.50m, result.TotalReturn, 2);
        Assert.Contains("1 contract(s), premium per share 1.00", result.Evidence);
        Assert.True(result.ComponentsReconcile);
    }

    [Fact]
    public void AChainQuotedAtZero_NamesTheStrategyButEarnsNoPremium()
    {
        var bars = new[] { Bar(2025, 5, 1, 40m), Bar(2025, 6, 2, 44m) };
        var contracts = new[] { Contract("call", bid: 0m, ask: 0m) };

        var result = PerformanceAttributionCalculator.Compute(bars, contracts);

        // The contract says how the position is built even when no premium was earned; the option type is read
        // case-insensitively.
        Assert.Equal(PositionStrategy.CoveredCall, result.Strategy);
        Assert.Equal(0.00m, result.PremiumIncomeReturn, 2);
        Assert.Equal(10.00m, result.TotalReturn, 2);
        Assert.Contains("0 contract(s), premium per share 0.00", result.Evidence);
    }

    [Fact]
    public void BalancedDailyReturns_GiveASharpeOfZeroWithRealVolatility()
    {
        // +10% then -10%: a mean daily return of exactly zero over a non-zero deviation, so the ratio is 0.
        var bars = new[] { Bar(2025, 1, 2, 100m), Bar(2025, 2, 3, 110m), Bar(2025, 3, 3, 99m) };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.NotNull(result.SharpeRatio);
        Assert.Equal(0.00m, result.SharpeRatio!.Value, 2);
        Assert.Equal(-1.00m, result.CapitalGainReturn, 2);
        Assert.Equal(10.00m, result.MaxDrawdown, 2);
    }

    [Fact]
    public void AdjustedClose_IsNotUsedForTheCapitalGain()
    {
        // The adjusted close folds the dividend into the price; using it would report 15.79% plus the dividend.
        var bars = new[]
        {
            Bar(2025, 1, 2, 100m, adjustedClose: 95m),
            Bar(2025, 12, 31, 110m, adjustedClose: 110m),
        };

        var result = PerformanceAttributionCalculator.Compute(bars, []);

        Assert.Equal(10.00m, result.CapitalGainReturn, 2);
    }

    private static TradeBar Bar(
        int year,
        int month,
        int day,
        decimal close,
        decimal dividend = 0m,
        decimal? adjustedClose = null) =>
        new()
        {
            TradingDate = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc),
            Open = close,
            High = close,
            Low = close,
            Close = close,
            AdjustedClose = adjustedClose ?? close,
            Volume = 1000,
            Dividend = dividend,
        };

    private static OptionContract Contract(string optionType, decimal bid, decimal ask) =>
        new()
        {
            ContractId = Guid.NewGuid().ToString(),
            OptionType = optionType,
            Bid = bid,
            Ask = ask,
        };
}
