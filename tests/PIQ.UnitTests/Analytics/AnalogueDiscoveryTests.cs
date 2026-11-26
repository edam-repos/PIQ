using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0143</c> and <c>DEC-114</c>: an analogue is an earlier recorded window compared on the shape of its path,
/// its outcome is what the record shows happened after it, a candidate can never overlap the window it is compared to,
/// and a series too short to hold earlier windows is a named absence.
/// </summary>
public sealed class AnalogueDiscoveryTests
{
    [Fact]
    public void EveryAnalogueEndsBeforeTheWindowItIsComparedTo()
    {
        var series = Series("SHAPES", Enumerable.Range(0, 40).Select(Shape).ToArray());

        var result = AnalogueDiscovery.Discover(series, windowSessions: 5, horizonSessions: 2, neighbours: 4);

        Assert.True(result.IsAssessable);
        Assert.Equal(4, result.Analogues.Count);
        Assert.NotNull(result.WindowStart);

        foreach (var analogue in result.Analogues)
        {
            Assert.True(analogue.WindowEnd < result.WindowStart, $"analogue ended {analogue.WindowEnd:yyyy-MM-dd}, window starts {result.WindowStart:yyyy-MM-dd}");
            Assert.True(analogue.OutcomeEnd > analogue.WindowEnd);
            Assert.True(analogue.PathDistance >= 0m);
        }
    }

    [Fact]
    public void TheNearestWindowsComeFirstAndTheRecordedOutcomesTravelWithThem()
    {
        // The series repeats a five-session rise then a five-session fall, so several earlier windows share the shape of
        // the asked-about window while the rest do not.
        var series = Series("CYCLE", Enumerable.Range(0, 40).Select(index => index % 10 < 5 ? 100m + (index % 5) : 104m - (index % 5)).ToArray());

        var result = AnalogueDiscovery.Discover(series, 5, 2, 3);

        Assert.True(result.IsAssessable);
        Assert.Equal(3, result.Analogues.Count);
        Assert.True(result.Candidates >= AnalogueDiscovery.MinimumCandidates);

        var distances = result.Analogues.Select(analogue => analogue.PathDistance).ToArray();
        Assert.Equal(distances.OrderBy(distance => distance).ToArray(), distances);

        // The closest analogue repeats the asked-about shape exactly, so its distance is zero and its own recorded
        // outcome is reported beside it rather than a modelled one.
        Assert.Equal(0m, result.Analogues[0].PathDistance);
        Assert.NotNull(result.MedianForwardReturnPercent);
        Assert.NotNull(result.MeanForwardVolatilityPercent);
        Assert.Contains("not a forecast", result.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void ASeriesWithTooFewEarlierWindowsIsANamedAbsenceWithItsCounts()
    {
        var result = AnalogueDiscovery.Discover(Series("SHORT", 100m, 101m, 102m, 103m), 5, 2, 3);

        Assert.False(result.IsAssessable);
        Assert.Empty(result.Analogues);
        Assert.NotNull(result.Reason);
        Assert.Contains("SHORT holds 4 recorded session(s)", result.Reason, StringComparison.Ordinal);
        Assert.Contains("needs at least 14", result.Reason, StringComparison.Ordinal);
        Assert.Equal(64, result.EvidenceFingerprint.Length);
    }

    [Fact]
    public void TheSameRecordReproducesTheSameAnalogueAndFingerprint()
    {
        var series = Series("STABLE", Enumerable.Range(0, 40).Select(Shape).ToArray());
        var first = AnalogueDiscovery.Discover(series, 5, 2, 3);
        var second = AnalogueDiscovery.Discover(series, 5, 2, 3);

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
        Assert.Equal(
            first.Analogues.Select(analogue => analogue.WindowStart).ToArray(),
            second.Analogues.Select(analogue => analogue.WindowStart).ToArray());
    }

    [Fact]
    public void TheNeighbourCountIsBoundedRatherThanTrusted()
    {
        var series = Series("BOUND", Enumerable.Range(0, 40).Select(Shape).ToArray());

        var result = AnalogueDiscovery.Discover(series, 5, 2, neighbours: 99);

        Assert.True(result.Analogues.Count <= AnalogueDiscovery.MaximumNeighbours);
        Assert.True(result.Analogues.Count <= result.Candidates);
    }

    private static decimal Shape(int index) => index % 12 < 6
        ? 100m + (index % 6) * 2m
        : 120m - (index % 6) * 3m;

    private static RecordedBarSeries Series(string symbol, params decimal[] closes)
    {
        var bars = new TradeBar[closes.Length];
        var first = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        for (var index = 0; index < closes.Length; index++)
        {
            bars[index] = new TradeBar
            {
                TradingDate = first.AddDays(index),
                Open = closes[index],
                High = closes[index],
                Low = closes[index],
                Close = closes[index],
                AdjustedClose = closes[index],
                Volume = 1_000_000,
            };
        }

        return new RecordedBarSeries(Guid.NewGuid(), symbol, closes.Length, bars);
    }
}
