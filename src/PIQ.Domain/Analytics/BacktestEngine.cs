using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Evaluates a <see cref="BacktestRuleSet"/> over the bars the platform recorded (<c>WI-0129</c>, <c>DEC-103</c> …
/// <c>DEC-105</c>): one pure function, no clock, no network, no storage and no look-ahead.
/// </summary>
/// <remarks>
/// <para>
/// <b>It is the platform's arithmetic.</b> Replaying a rule set over recorded closes in the browser is the arithmetic
/// <c>DEC-035</c> forbids; this function exists so the number a reader sees is one the platform can reproduce from the
/// rows it read and the rule set it names (<c>DEC-070</c>, <c>DEC-078</c>).
/// </para>
/// <para>
/// <b>Signals are read after the close and executed at the next open.</b> Both averages at session <c>t</c> use closes up
/// to and including <c>t</c>; the trade they produce therefore cannot execute at <c>t</c>'s own price. It executes at the
/// recorded open of session <c>t + 1</c>. A rule set that cannot be executed — no next recorded session, or a
/// non-positive recorded open — is left unevaluated rather than filled from a price the platform did not record
/// (<c>DEC-105</c>).
/// </para>
/// <para>
/// <b>A missing session is a fact, not a gap to interpolate.</b> The windows count recorded sessions, so a calendar gap
/// widens the period an average spans and is visible in the trade's sessions; no session is invented and no close is
/// carried forward (<c>DEC-080</c>'s rule, applied to a longer series).
/// </para>
/// </remarks>
public static class BacktestEngine
{
    /// <summary>Decimal places a return, a drawdown or a compounded result is rounded to.</summary>
    public const int ValueScale = 4;

    /// <summary>What an opportunity with no recorded session says.</summary>
    public const string NoBarsNote =
        "No daily bar is recorded for this opportunity, so no rule set can be evaluated. The market-data ingestion path " +
        "writes one row per session; an empty history is a recorded absence, not a failure of this read.";

    private static readonly BacktestStatistics EmptyStatistics = new(0, 0, 0, 0, 0, 0m, 0m, 0m, 0m, 0m);

    /// <summary>Evaluates the rule set over one opportunity's recorded bars, oldest first.</summary>
    /// <param name="series">Recorded bars of one opportunity, oldest first, as the repository returned them.</param>
    /// <param name="ruleSet">The rule set to evaluate; already validated by <see cref="BacktestRuleSet.Validate"/>.</param>
    /// <returns>
    /// The coverage, the trades the recorded window supports, what the closed trades did and a digest of the result. A
    /// history too short for the rule set produces no trade and a note naming the shortfall; it never produces a zero
    /// return.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> or <paramref name="ruleSet"/> is null.</exception>
    public static RecordedBacktestResult Evaluate(RecordedBarSeries series, BacktestRuleSet ruleSet)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(ruleSet);

        var bars = series.Bars;
        var evaluatedSessions = bars.Count < ruleSet.SlowWindow ? 0 : bars.Count - ruleSet.SlowWindow + 1;

        var coverage = new RecordedHistoryCoverage(
            bars.Count == 0 ? null : bars[0].TradingDate,
            bars.Count == 0 ? null : bars[^1].TradingDate,
            bars.Count,
            bars.Count < 2 ? 0 : (bars[^1].TradingDate - bars[0].TradingDate).Days,
            evaluatedSessions);

        if (bars.Count < ruleSet.SlowWindow + 1)
        {
            var note = bars.Count == 0 ? NoBarsNote : ShortHistoryNote(bars.Count, coverage.SpanDays, ruleSet);

            return new RecordedBacktestResult(
                series.OpportunityId,
                series.Symbol,
                ruleSet,
                coverage,
                [],
                EmptyStatistics,
                note,
                Fingerprint(ruleSet, coverage, []));
        }

        var trades = Run(bars, ruleSet);

        return new RecordedBacktestResult(
            series.OpportunityId,
            series.Symbol,
            ruleSet,
            coverage,
            trades,
            Summarise(trades),
            series.TotalRecordedBars > bars.Count
                ? TruncationNote(bars.Count, series.TotalRecordedBars)
                : null,
            Fingerprint(ruleSet, coverage, trades));
    }

    private static string TruncationNote(int evaluated, int recorded) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{evaluated} of the {recorded} recorded sessions were evaluated: the history read is bounded to the most recent {evaluated}. The coverage, the trades and the statistics describe that window only.");

    private static string ShortHistoryNote(int sessions, int spanDays, BacktestRuleSet ruleSet) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{sessions} recorded session(s) spanning {spanDays} day(s) are held; this rule set needs {ruleSet.SlowWindow} recorded closes to compute its slow average and one more session to execute the first signal, so no trade can be evaluated. The platform evaluates the history it recorded and makes no claim about history it does not hold.");

    private static List<BacktestTrade> Run(IReadOnlyList<TradeBar> bars, BacktestRuleSet ruleSet)
    {
        var fast = RollingMeans(bars, ruleSet.FastWindow);
        var slow = RollingMeans(bars, ruleSet.SlowWindow);
        var trades = new List<BacktestTrade>();

        var isLong = false;
        var entrySignalIndex = -1;
        var sequence = 0;

        // The slow average is the later of the two, so the first index at which both exist is SlowWindow - 1.
        for (var index = ruleSet.SlowWindow - 1; index < bars.Count; index++)
        {
            var isAbove = fast[index] is { } fastValue
                && slow[index] is { } slowValue
                && fastValue > slowValue;

            if (!isLong && isAbove)
            {
                // A signal on the last recorded session has no session to execute in: no trade is reported.
                if (index + 1 >= bars.Count || bars[index + 1].Open <= 0m)
                {
                    continue;
                }

                isLong = true;
                entrySignalIndex = index;
                continue;
            }

            if (!isLong || isAbove)
            {
                continue;
            }

            // The exit signal exists, but it needs a next recorded session and a usable recorded open to execute against.
            if (index + 1 >= bars.Count || bars[index + 1].Open <= 0m)
            {
                break;
            }

            sequence++;
            trades.Add(ClosedTrade(sequence, bars, entrySignalIndex, index));
            isLong = false;
            entrySignalIndex = -1;
        }

        if (isLong)
        {
            sequence++;
            trades.Add(OpenTrade(sequence, bars, entrySignalIndex));
        }

        return trades;
    }

    private static BacktestTrade ClosedTrade(
        int sequence,
        IReadOnlyList<TradeBar> bars,
        int entrySignalIndex,
        int exitSignalIndex)
    {
        var entrySignal = bars[entrySignalIndex];
        var entry = bars[entrySignalIndex + 1];
        var exitSignal = bars[exitSignalIndex];
        var exit = bars[exitSignalIndex + 1];
        var returnPercent = Math.Round(
            (exit.Open - entry.Open) / entry.Open * 100m,
            ValueScale,
            MidpointRounding.AwayFromZero);

        return new BacktestTrade(
            sequence,
            entrySignal.TradingDate,
            entry.TradingDate,
            entry.Open,
            exitSignal.TradingDate,
            exit.TradingDate,
            exit.Open,
            returnPercent,
            false,
            TradeFingerprint(sequence, entrySignal, entry, exitSignal, exit));
    }

    private static BacktestTrade OpenTrade(int sequence, IReadOnlyList<TradeBar> bars, int entrySignalIndex)
    {
        var entrySignal = bars[entrySignalIndex];
        var entry = bars[entrySignalIndex + 1];

        return new BacktestTrade(
            sequence,
            entrySignal.TradingDate,
            entry.TradingDate,
            entry.Open,
            null,
            null,
            null,
            null,
            true,
            TradeFingerprint(sequence, entrySignal, entry, null, null));
    }

    /// <summary>
    /// The arithmetic mean of the recorded closes of every window that has one, indexed like <paramref name="bars"/>:
    /// <c>result[i]</c> is <c>null</c> for the first <c>window - 1</c> sessions and the window's mean from then on.
    /// </summary>
    private static decimal?[] RollingMeans(IReadOnlyList<TradeBar> bars, int window)
    {
        var means = new decimal?[bars.Count];
        var runningTotal = 0m;

        for (var index = 0; index < bars.Count; index++)
        {
            if (index >= window)
            {
                runningTotal -= bars[index - window].Close;
            }

            runningTotal += bars[index].Close;

            if (index >= window - 1)
            {
                means[index] = runningTotal / window;
            }
        }

        return means;
    }

    private static BacktestStatistics Summarise(List<BacktestTrade> trades)
    {
        var closed = trades.FindAll(trade => !trade.IsOpen);
        var open = trades.Count - closed.Count;

        if (closed.Count == 0)
        {
            return EmptyStatistics with { OpenTrades = open };
        }

        var returns = new decimal[closed.Count];

        for (var index = 0; index < closed.Count; index++)
        {
            returns[index] = closed[index].ReturnPercent!.Value;
        }

        var wins = 0;
        var losses = 0;
        var flats = 0;
        var total = 0m;

        foreach (var value in returns)
        {
            if (value > 0m)
            {
                wins++;
            }
            else if (value < 0m)
            {
                losses++;
            }
            else
            {
                flats++;
            }

            total += value;
        }

        var median = Median(returns);
        var compounded = CompoundedReturnPercent(returns);

        return new BacktestStatistics(
            closed.Count,
            open,
            wins,
            losses,
            flats,
            Math.Round(wins * 100m / closed.Count, ValueScale, MidpointRounding.AwayFromZero),
            Math.Round(total / closed.Count, ValueScale, MidpointRounding.AwayFromZero),
            Math.Round(median, ValueScale, MidpointRounding.AwayFromZero),
            compounded,
            MaxDrawdownPercent(returns));
    }

    private static decimal Median(decimal[] returns)
    {
        var ordered = (decimal[])returns.Clone();
        Array.Sort(ordered);

        if (ordered.Length == 0)
        {
            return 0m;
        }

        var middle = ordered.Length / 2;

        return ordered.Length % 2 == 1
            ? ordered[middle]
            : (ordered[middle - 1] + ordered[middle]) / 2m;
    }

    /// <summary>
    /// The rule set's closed trades as one percentage, compounding each recorded return in execution order: the whole
    /// notional is in one long position at a time (<c>DEC-103</c>).
    /// </summary>
    private static decimal CompoundedReturnPercent(decimal[] returns)
    {
        var equity = 1m;

        foreach (var value in returns)
        {
            equity *= 1m + (value / 100m);
        }

        return Math.Round((equity - 1m) * 100m, ValueScale, MidpointRounding.AwayFromZero);
    }

    /// <summary>The largest fall from a running peak of the closed-trade equity path, as a positive percentage.</summary>
    private static decimal MaxDrawdownPercent(decimal[] returns)
    {
        var equity = 1m;
        var peak = 1m;
        var drawdown = 0m;

        foreach (var value in returns)
        {
            equity *= 1m + (value / 100m);

            if (equity > peak)
            {
                peak = equity;
            }

            if (peak <= 0m)
            {
                continue;
            }

            var fall = (peak - equity) / peak * 100m;

            if (fall > drawdown)
            {
                drawdown = fall;
            }
        }

        return Math.Round(drawdown, ValueScale, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Digest of exactly the inputs and the outcome: the rule set, the recorded coverage and every trade's sessions and
    /// prices. The clock is deliberately absent, so the same rows and the same rule set hash the same tomorrow
    /// (<c>DEC-039</c>).
    /// </summary>
    private static string Fingerprint(
        BacktestRuleSet ruleSet,
        RecordedHistoryCoverage coverage,
        IReadOnlyList<BacktestTrade> trades)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture,
            $"bt|{BacktestRuleSet.StrategyName}|{ruleSet.FastWindow}/{ruleSet.SlowWindow}|{Date(coverage.FirstRecordedSession)}|{Date(coverage.LastRecordedSession)}|{coverage.RecordedSessions}|{coverage.SpanDays}|{coverage.EvaluatedSessions};");

        foreach (var trade in trades)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{trade.Sequence}|{trade.EntrySignalSession:yyyy-MM-dd}|{trade.EntrySession:yyyy-MM-dd}|{trade.EntryPrice.ToString(CultureInfo.InvariantCulture)}|{Date(trade.ExitSignalSession)}|{Date(trade.ExitSession)}|{trade.ExitPrice?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{(trade.IsOpen ? 1 : 0)};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static string TradeFingerprint(
        int sequence,
        TradeBar entrySignal,
        TradeBar entry,
        TradeBar? exitSignal,
        TradeBar? exit)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture,
            $"btt|{sequence}|{entrySignal.TradingDate:yyyy-MM-dd}|{entry.TradingDate:yyyy-MM-dd}|{entry.Open.ToString(CultureInfo.InvariantCulture)}|{exitSignal?.TradingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-"}|{exit?.TradingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-"}|{exit?.Open.ToString(CultureInfo.InvariantCulture) ?? "-"};");

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static string Date(DateTime? session) =>
        session?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-";
}
