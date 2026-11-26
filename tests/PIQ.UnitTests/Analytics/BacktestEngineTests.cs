using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0128</c> … <c>WI-0131</c> and <c>DEC-103</c> … <c>DEC-105</c>: a backtest is the platform's replay of a
/// recorded rule set over recorded bars, a signal is executed at the next session's recorded open rather than its own,
/// an unevaluated trade is open rather than marked to the final close, the coverage says what the platform actually
/// held, and the same rows and rule set produce the same fingerprint.
/// </summary>
public sealed class BacktestEngineTests
{
    [Fact]
    public void AValidRuleSetNamesItsWindowsAndTheSessionsItNeeds()
    {
        var ruleSet = BacktestRuleSet.Create(fastWindow: 20, slowWindow: 50);

        Assert.Equal(20, ruleSet.FastWindow);
        Assert.Equal(50, ruleSet.SlowWindow);
        Assert.Equal(50, ruleSet.MinimumSessions);
        Assert.Equal("MA-20/MA-50 long-only crossover", ruleSet.Label);
        Assert.Equal(ruleSet, BacktestRuleSet.Validate(20, 50).RuleSet);
    }

    [Theory]
    [InlineData(1, 50)]
    [InlineData(5, 5)]
    [InlineData(6, 3)]
    [InlineData(20, 201)]
    public void ARuleSetTheCrossoverCannotEvaluateIsRefusedWithItsReason(int fastWindow, int slowWindow)
    {
        var validation = BacktestRuleSet.Validate(fastWindow, slowWindow);

        Assert.False(validation.IsValid);
        Assert.Null(validation.RuleSet);
        Assert.False(string.IsNullOrWhiteSpace(validation.Reason));
        Assert.Throws<ArgumentException>(() => BacktestRuleSet.Create(fastWindow, slowWindow));
    }

    [Fact]
    public void TheEntryExecutesAtTheNextRecordedSessionsOpenNotAtTheSignalSessionsClose()
    {
        // Closes rise through 15 and fall back to 12; the opens sit half a point above each close so the two prices
        // cannot be confused, and the fixture can prove which one the engine used.
        var closes = new[] { 10m, 11m, 12m, 13m, 14m, 15m, 14m, 13m, 12m };
        var series = Series(closes, opens: closes.Select(close => close + 0.5m).ToArray());

        var result = BacktestEngine.Evaluate(series, BacktestRuleSet.Create(2, 3));

        var trade = Assert.Single(result.Trades);
        Assert.False(trade.IsOpen);

        // The faster average crosses above the slower one on session 2's close; the trade executes on session 3's open.
        Assert.Equal(series.Bars[2].TradingDate, trade.EntrySignalSession);
        Assert.Equal(series.Bars[3].TradingDate, trade.EntrySession);
        Assert.Equal(13.5m, trade.EntryPrice);

        // The crossover back down happens on session 7's close and executes on session 8's open.
        Assert.Equal(series.Bars[7].TradingDate, trade.ExitSignalSession);
        Assert.Equal(series.Bars[8].TradingDate, trade.ExitSession);
        Assert.Equal(12.5m, trade.ExitPrice);

        // (12.5 - 13.5) / 13.5, rounded to four places away from zero.
        Assert.Equal(-7.4074m, trade.ReturnPercent);
    }

    [Fact]
    public void ASignalOnTheLastRecordedSessionOpensNoTradeBecauseThereIsNoSessionToExecuteIn()
    {
        // The crossover only happens on the last session, so the trade it implies can never be executed.
        var result = BacktestEngine.Evaluate(Series(10m, 9m, 9m, 12m), BacktestRuleSet.Create(2, 3));

        Assert.Empty(result.Trades);
        Assert.Null(result.Note);
        Assert.Equal(0, result.Statistics.ClosedTrades);
        Assert.Equal(0, result.Statistics.OpenTrades);
    }

    [Fact]
    public void AnUnevaluatedTradeIsReportedOpenAndNeverMarkedToTheFinalClose()
    {
        // Enters on session 3's signal, and the exit signal arrives on the last session: nothing can execute it.
        var result = BacktestEngine.Evaluate(Series(10m, 10m, 10m, 20m, 20m, 20m), BacktestRuleSet.Create(2, 3));

        var trade = Assert.Single(result.Trades);
        Assert.True(trade.IsOpen);
        Assert.Null(trade.ExitSignalSession);
        Assert.Null(trade.ExitSession);
        Assert.Null(trade.ExitPrice);
        Assert.Null(trade.ReturnPercent);
        Assert.Equal(20m, trade.EntryPrice);

        // An open trade contributes to no ratio: zero closed trades is zero, not "100% of nothing".
        Assert.Equal(0, result.Statistics.ClosedTrades);
        Assert.Equal(1, result.Statistics.OpenTrades);
        Assert.Equal(0m, result.Statistics.WinRatePercent);
        Assert.Equal(0m, result.Statistics.CompoundedReturnPercent);
        Assert.Equal(0m, result.Statistics.MaxDrawdownPercent);
    }

    [Fact]
    public void TheClosedTradesProduceTheExactStatisticsOverTheirRecordedReturns()
    {
        // Two round trips that each buy at 20 and sell at 10: -50% twice. The equity path is 1 → 0.5 → 0.25, so the
        // compounded result is -75% and the peak-to-trough drawdown reaches 75%.
        var closes = new[]
        {
            10m, 10m, 10m, 20m, 20m, 20m, 10m, 10m, 10m, 20m, 20m, 20m, 10m,
        };

        var result = BacktestEngine.Evaluate(Series(closes), BacktestRuleSet.Create(2, 3));

        Assert.Equal(2, result.Trades.Count);
        Assert.All(result.Trades, trade => Assert.Equal(-50m, trade.ReturnPercent));

        var statistics = result.Statistics;
        Assert.Equal(2, statistics.ClosedTrades);
        Assert.Equal(0, statistics.OpenTrades);
        Assert.Equal(0, statistics.WinningTrades);
        Assert.Equal(2, statistics.LosingTrades);
        Assert.Equal(0, statistics.FlatTrades);
        Assert.Equal(0m, statistics.WinRatePercent);
        Assert.Equal(-50m, statistics.MeanReturnPercent);
        Assert.Equal(-50m, statistics.MedianReturnPercent);
        Assert.Equal(-75m, statistics.CompoundedReturnPercent);
        Assert.Equal(75m, statistics.MaxDrawdownPercent);
    }

    [Fact]
    public void TheCoverageReportsTheRecordedWindowAndTheSessionsThatCouldCarryASignal()
    {
        var series = Series(Enumerable.Repeat(100m, 13).ToArray());

        var result = BacktestEngine.Evaluate(series, BacktestRuleSet.Create(2, 3));

        Assert.Equal(series.Bars[0].TradingDate, result.Coverage.FirstRecordedSession);
        Assert.Equal(series.Bars[^1].TradingDate, result.Coverage.LastRecordedSession);
        Assert.Equal(13, result.Coverage.RecordedSessions);
        Assert.Equal(12, result.Coverage.SpanDays);

        // Sessions 0 and 1 have no slow average; every session from index 2 carries a signal.
        Assert.Equal(11, result.Coverage.EvaluatedSessions);
    }

    [Fact]
    public void AnEmptyHistoryIsANamedAbsenceRatherThanAZeroResult()
    {
        var series = new RecordedBarSeries(Guid.NewGuid(), "EMPTY", 0, []);

        var result = BacktestEngine.Evaluate(series, BacktestRuleSet.Default);

        Assert.Equal(BacktestEngine.NoBarsNote, result.Note);
        Assert.Empty(result.Trades);
        Assert.Equal(0, result.Coverage.RecordedSessions);
        Assert.Null(result.Coverage.FirstRecordedSession);
        Assert.Null(result.Coverage.LastRecordedSession);
        Assert.Equal(0, result.Coverage.SpanDays);
        Assert.Equal(0, result.Coverage.EvaluatedSessions);
        Assert.Equal(0, result.Statistics.ClosedTrades);
        Assert.Equal(64, result.EvidenceFingerprint.Length);
    }

    [Fact]
    public void AHistoryShorterThanTheRuleSetNamesTheShortfallItNeeds()
    {
        var result = BacktestEngine.Evaluate(Series(100m, 101m, 102m), BacktestRuleSet.Default);

        Assert.Empty(result.Trades);
        Assert.NotNull(result.Note);
        Assert.Contains("50", result.Note, StringComparison.Ordinal);
        Assert.Contains("3 recorded session(s)", result.Note, StringComparison.Ordinal);
        Assert.Equal(3, result.Coverage.RecordedSessions);
        Assert.Equal(0, result.Coverage.EvaluatedSessions);
    }

    [Fact]
    public void AFlatHistoryProducesNoTradeBecauseTheAveragesNeverCross()
    {
        var result = BacktestEngine.Evaluate(Series(Enumerable.Repeat(100m, 20).ToArray()), BacktestRuleSet.Create(2, 3));

        Assert.Empty(result.Trades);
        Assert.Null(result.Note);
        Assert.Equal(18, result.Coverage.EvaluatedSessions);
    }

    [Fact]
    public void TheSameBarsAndRuleSetProduceTheSameFingerprintAndACloseChangesIt()
    {
        var closes = new[] { 10m, 11m, 12m, 13m, 12m, 11m, 12m, 14m, 16m, 15m, 13m };
        var first = BacktestEngine.Evaluate(Series(closes), BacktestRuleSet.Create(2, 3));
        var second = BacktestEngine.Evaluate(Series(closes), BacktestRuleSet.Create(2, 3));

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
        Assert.Equal(64, first.EvidenceFingerprint.Length);

        var changed = (decimal[])closes.Clone();
        changed[8] += 1m;
        var third = BacktestEngine.Evaluate(Series(changed), BacktestRuleSet.Create(2, 3));

        Assert.NotEqual(first.EvidenceFingerprint, third.EvidenceFingerprint);
    }

    [Fact]
    public void EveryTradeCarriesItsOwnEvidenceFingerprint()
    {
        var closes = new[] { 10m, 10m, 10m, 20m, 20m, 20m, 10m, 10m, 10m, 20m, 20m, 20m, 10m };

        var result = BacktestEngine.Evaluate(Series(closes), BacktestRuleSet.Create(2, 3));

        Assert.NotEmpty(result.Trades);
        Assert.All(result.Trades, trade => Assert.Equal(64, trade.EvidenceFingerprint.Length));
        Assert.Equal(
            result.Trades.Count,
            result.Trades.Select(trade => trade.EvidenceFingerprint).Distinct().Count());
    }

    [Fact]
    public void NoTradeIsEverExecutedAtOrBeforeTheSessionThatProducedItsSignal()
    {
        // A zigzag that crosses repeatedly, so the invariant is checked over many trades rather than one.
        var closes = new[]
        {
            100m, 102m, 104m, 103m, 101m, 99m, 98m, 100m, 103m, 106m, 105m, 102m, 99m, 97m, 99m, 102m, 104m, 101m,
            98m, 96m, 99m, 103m, 107m, 106m, 103m, 100m, 98m, 101m, 105m, 109m,
        };
        var series = Series(closes, opens: closes.Select(close => close - 0.25m).ToArray());

        var result = BacktestEngine.Evaluate(series, BacktestRuleSet.Create(3, 5));

        Assert.NotEmpty(result.Trades);

        foreach (var trade in result.Trades)
        {
            Assert.True(trade.EntrySession > trade.EntrySignalSession);
            Assert.Equal(
                series.Bars.Single(bar => bar.TradingDate == trade.EntrySession).Open,
                trade.EntryPrice);

            if (trade.IsOpen)
            {
                continue;
            }

            Assert.NotNull(trade.ExitSession);
            Assert.NotNull(trade.ExitSignalSession);
            Assert.True(trade.ExitSession > trade.ExitSignalSession);
            Assert.True(trade.ExitSignalSession >= trade.EntrySession);
            Assert.Equal(
                series.Bars.Single(bar => bar.TradingDate == trade.ExitSession).Open,
                trade.ExitPrice);
        }
    }

    [Fact]
    public void AHistoryTheReadCouldNotReachWholeSaysHowMuchItEvaluated()
    {
        var series = new RecordedBarSeries(
            Guid.NewGuid(),
            "TRUNCATED",
            TotalRecordedBars: 9000,
            Bars: Series(Enumerable.Range(0, 7000).Select(index => 100m + (index % 7)).ToArray()).Bars);

        var result = BacktestEngine.Evaluate(series, BacktestRuleSet.Create(2, 3));

        Assert.NotNull(result.Note);
        Assert.Contains("7000 of the 9000", result.Note, StringComparison.Ordinal);
        Assert.Equal(7000, result.Coverage.RecordedSessions);
    }

    private static RecordedBarSeries Series(params decimal[] closes) =>
        Series(closes, opens: closes);

    private static RecordedBarSeries Series(decimal[] closes, decimal[] opens)
    {
        var bars = new TradeBar[closes.Length];
        var first = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        for (var index = 0; index < closes.Length; index++)
        {
            bars[index] = new TradeBar
            {
                TradingDate = first.AddDays(index),
                Open = opens[index],
                High = Math.Max(opens[index], closes[index]),
                Low = Math.Min(opens[index], closes[index]),
                Close = closes[index],
                AdjustedClose = closes[index],
                Volume = 1_000_000,
            };
        }

        return new RecordedBarSeries(Guid.NewGuid(), "TEST", closes.Length, bars);
    }
}
