using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0102</c> and <c>DEC-078</c> … <c>DEC-080</c>: the moving average is the platform's own arithmetic over
/// recorded closes, it exists only where a full window sits behind it, a short history produces no line at all, a
/// calendar gap widens the window instead of voiding the point, and every point carries a digest of exactly the closes
/// and sessions it read.
/// </summary>
public sealed class MovingAverageSeriesCalculatorTests
{
    [Fact]
    public void TheDefaultWindowIsFiftyRecordedSessionsAndItsLabelNamesThem()
    {
        Assert.Equal(50, MovingAverageWindows.Default);
        Assert.Equal("MA-50", MovingAverageWindows.Name(MovingAverageWindows.Default));
    }

    [Fact]
    public void AFullWindowAveragesTheRecordedClosesAndIsPlottedOnItsNewestSession()
    {
        var series = Series(10m, 11m, 12m, 13m, 14m);

        var line = MovingAverageSeriesCalculator.Compute(series, window: 5);

        var point = Assert.Single(line.Points);
        Assert.Equal(12m, point.Value);
        Assert.Equal(5, line.Window);
        Assert.Equal("MA-5", line.Label);
        Assert.Equal(5, line.SessionsRead);
        Assert.Equal(1, line.ComputablePoints);
        Assert.Null(line.Note);

        // The point is plotted on the window's newest session and names the window it averaged: the evidence travels.
        Assert.Equal(series.Bars[^1].TradingDate, point.TradingDate);
        Assert.Equal(series.Bars[0].TradingDate, point.WindowFirstSession);
        Assert.Equal(series.Bars[^1].TradingDate, point.WindowLastSession);
        Assert.Equal(5, point.WindowSessions);
    }

    [Fact]
    public void TheLeadingSessionsHaveNoPointBecauseNoFullWindowSitsBehindThem()
    {
        var series = Series(10m, 12m, 14m, 16m, 18m, 20m);

        var line = MovingAverageSeriesCalculator.Compute(series, window: 3);

        // Sessions 1 and 2 have fewer than three sessions behind them: they are absent, not zero.
        Assert.Equal(4, line.Points.Count);
        Assert.Equal(series.Bars[2].TradingDate, line.Points[0].TradingDate);
        Assert.Equal(12m, line.Points[0].Value);
        Assert.Equal(series.Bars[5].TradingDate, line.Points[^1].TradingDate);
        Assert.Equal(18m, line.Points[^1].Value);

        Assert.DoesNotContain(line.Points, point => point.TradingDate <= series.Bars[1].TradingDate);
        Assert.DoesNotContain(line.Points, point => point.Value == 0m);
    }

    [Fact]
    public void ASeriesShorterThanTheWindowProducesNoLineAndSaysHowManySessionsItNeeds()
    {
        var line = MovingAverageSeriesCalculator.Compute(Series(10m, 11m, 12m), window: 50);

        Assert.Empty(line.Points);
        Assert.Equal(0, line.ComputablePoints);
        Assert.Equal(3, line.SessionsRead);
        Assert.Equal("MA-50", line.Label);
        Assert.NotNull(line.Note);
        Assert.Contains("MA-50", line.Note, StringComparison.Ordinal);
        Assert.Contains("50", line.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void ACalendarGapInTheRecordedSessionsWidensTheWindowAndIsRecordedInsteadOfVoidingThePoint()
    {
        // Sessions 3 and 4 are missing: the window is three *recorded* sessions, so the third point averages sessions
        // 1, 2 and 5 and reports that span. Nothing is interpolated across the gap and no point is lost (DEC-080).
        var series = SeriesOn(
            (new DateTime(2026, 11, 2), 10m),
            (new DateTime(2026, 11, 3), 11m),
            (new DateTime(2026, 11, 6), 12m),
            (new DateTime(2026, 11, 9), 13m),
            (new DateTime(2026, 11, 10), 14m));

        var line = MovingAverageSeriesCalculator.Compute(series, window: 3);

        Assert.Equal(3, line.Points.Count);
        Assert.Equal(new DateTime(2026, 11, 6), line.Points[0].TradingDate);
        Assert.Equal(11m, line.Points[0].Value);
        Assert.Equal(new DateTime(2026, 11, 2), line.Points[0].WindowFirstSession);
        Assert.Equal(new DateTime(2026, 11, 6), line.Points[0].WindowLastSession);
        Assert.Equal(3, line.Points[0].WindowSessions);
        Assert.Null(line.Note);
    }

    [Fact]
    public void TheValueIsRoundedToFourDecimalPlacesAwayFromZero()
    {
        var line = MovingAverageSeriesCalculator.Compute(Series(1m, 2m, 2m), window: 3);

        // 5 / 3 = 1.666666…; the served number is 1.6667, not a longer division nobody can read.
        Assert.Equal(1.6667m, Assert.Single(line.Points).Value);
    }

    [Fact]
    public void EachPointCarriesADigestOfItsOwnWindowAndNotOfTheClock()
    {
        var first = MovingAverageSeriesCalculator.Compute(Series(10m, 20m, 30m), window: 3);
        var sameRowsAgain = MovingAverageSeriesCalculator.Compute(Series(10m, 20m, 30m), window: 3);

        // Same evidence, same digest: the number is reproducible (DEC-039).
        Assert.Equal(first.Points[0].EvidenceFingerprint, sameRowsAgain.Points[0].EvidenceFingerprint);
        Assert.Equal(64, first.Points[0].EvidenceFingerprint.Length);
        Assert.All(first.Points[0].EvidenceFingerprint, character => Assert.True(Uri.IsHexDigit(character)));

        // A different close is different evidence; so is a different window over the same closes.
        var changedClose = MovingAverageSeriesCalculator.Compute(Series(10m, 20m, 31m), window: 3);
        var changedWindow = MovingAverageSeriesCalculator.Compute(Series(10m, 20m, 30m), window: 2);

        Assert.NotEqual(first.Points[0].EvidenceFingerprint, changedClose.Points[0].EvidenceFingerprint);
        Assert.NotEqual(first.Points[0].EvidenceFingerprint, changedWindow.Points[^1].EvidenceFingerprint);
    }

    [Fact]
    public void AWindowIsClampedIntoThePlatformsBoundsAndNamedAfterWhatIsServed()
    {
        var tooShort = MovingAverageSeriesCalculator.Compute(Series(10m, 11m, 12m), window: 1);
        var tooLong = MovingAverageSeriesCalculator.Compute(Series(10m, 11m, 12m), window: 5_000);

        Assert.Equal(MovingAverageWindows.Minimum, tooShort.Window);
        Assert.Equal("MA-2", tooShort.Label);
        Assert.Equal(MovingAverageWindows.Maximum, tooLong.Window);
        Assert.Equal("MA-200", tooLong.Label);
        Assert.Empty(tooLong.Points);
    }

    [Fact]
    public void AWindowThatFitsExactlyProducesOnePoint()
    {
        var line = MovingAverageSeriesCalculator.Compute(Series(10m, 11m, 12m), window: 3);

        var point = Assert.Single(line.Points);
        Assert.Equal(11m, point.Value);
        Assert.Equal(line.SessionsRead, point.WindowSessions);
    }

    private static RecordedBarSeries Series(params decimal[] closes) =>
        SeriesOn(closes
            .Select((close, index) => (new DateTime(2026, 11, 2).AddDays(index), close))
            .ToArray());

    private static RecordedBarSeries SeriesOn(params (DateTime TradingDate, decimal Close)[] bars)
    {
        var rows = bars
            .Select(bar => new TradeBar
            {
                TradingDate = bar.TradingDate,
                Open = bar.Close,
                High = bar.Close,
                Low = bar.Close,
                Close = bar.Close,
                AdjustedClose = bar.Close,
                Volume = 1_000,
            })
            .ToArray();

        return new RecordedBarSeries(Guid.NewGuid(), "PIQ", rows.Length, rows);
    }
}
