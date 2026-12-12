using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.1</c> and <c>WI-0240</c>: the peer median is a median over the peers that could actually be measured,
/// the excluded peers are counted rather than silently dropped, and a cohort below three assessable peers produces no
/// median at all — a two-peer "median" would present two companies as a peer view.
/// </summary>
public sealed class PeerMultiplesTests
{
    [Fact]
    public void AnOddCohortTakesTheMiddleValue()
    {
        var median = PeerMultipleCalculator.Median("P/E", [40.12m, 24.34m, 14.41m]);

        Assert.True(median.IsAssessable);
        Assert.Equal(24.34m, median.Median);
        Assert.Equal(3, median.Count);
        Assert.Equal(0, median.Excluded);
        Assert.Equal(14.41m, median.Minimum);
        Assert.Equal(40.12m, median.Maximum);
        Assert.Equal("P/E", median.Measure);
    }

    [Fact]
    public void AnEvenCohortTakesTheMeanOfTheTwoMiddleValues()
    {
        var median = PeerMultipleCalculator.Median("P/S", [10.93m, 9.81m, 8.84m, 3.60m]);

        Assert.True(median.IsAssessable);
        Assert.Equal(9.325m, median.Median);
        Assert.Equal(4, median.Count);
    }

    [Fact]
    public void BelowThreeAssessablePeersThereIsNoMedianAndTheReasonSaysWhy()
    {
        var median = PeerMultipleCalculator.Median("P/E", [20.40m, 18.00m]);

        Assert.False(median.IsAssessable);
        Assert.Null(median.Median);
        Assert.Null(median.Minimum);
        Assert.Null(median.Maximum);
        Assert.Equal(2, median.Count);
        Assert.Contains("2 assessable peer(s)", median.Reason);
        Assert.Contains("3 are required", median.Reason);
    }

    [Fact]
    public void APeerWithNoComputableMultipleIsCountedAsExcludedNotAsZero()
    {
        // The null is TSM: 1 241 bars but no recorded statements, so it has no P/E at all.
        var median = PeerMultipleCalculator.Median("P/E", [40.12m, 24.34m, 14.41m, null]);

        Assert.True(median.IsAssessable);
        Assert.Equal(3, median.Count);
        Assert.Equal(1, median.Excluded);
        Assert.Equal(24.34m, median.Median);
        Assert.Contains("1 excluded", median.Reason);
    }

    [Fact]
    public void ACohortOfExclusionsAloneIsNotAMedian()
    {
        var median = PeerMultipleCalculator.Median("P/S", [null, null, null]);

        Assert.False(median.IsAssessable);
        Assert.Equal(0, median.Count);
        Assert.Equal(3, median.Excluded);
        Assert.Null(median.Median);
    }
}
