using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the geometry the recorded price and volume panel draws (<c>WI-0036</c> zone 3, <c>DEC-064</c>,
/// <c>DEC-066</c>): an empty series draws nothing, one session is one point rather than a fabricated trend, a flat
/// series is a flat line, and volume bars are proportional to the recorded peak.
/// </summary>
public sealed class PiqSeriesGeometryTests
{
    [Fact]
    public void AnEmptySeriesDrawsNothingAtAll()
    {
        Assert.Empty(PiqSeriesGeometry.Line([], 320d, 120d));
        Assert.Empty(PiqSeriesGeometry.VolumeBars([], 320d, 48d));
    }

    [Fact]
    public void OneRecordedSessionIsOnePointInTheMiddleRatherThanALine()
    {
        var points = PiqSeriesGeometry.Line([42m], 320d, 120d);

        var single = Assert.Single(points);
        Assert.Equal(160d, single.X, precision: 6);
        Assert.Equal(60d, single.Y, precision: 6);
    }

    [Fact]
    public void TheOldestRecordedSessionIsAtTheLeftEdgeAndTheNewestAtTheRight()
    {
        var points = PiqSeriesGeometry.Line([10m, 20m, 15m], 300d, 100d);

        Assert.Equal(3, points.Count);
        Assert.Equal(0d, points[0].X, precision: 6);
        Assert.Equal(150d, points[1].X, precision: 6);
        Assert.Equal(300d, points[2].X, precision: 6);

        // The largest recorded close is drawn at the top of the canvas, the smallest at the bottom.
        Assert.Equal(0d, points[1].Y, precision: 6);
        Assert.Equal(100d, points[0].Y, precision: 6);
    }

    [Fact]
    public void AFlatSeriesIsAHorizontalLineInsteadOfADivisionByZero()
    {
        var points = PiqSeriesGeometry.Line([7m, 7m, 7m], 300d, 100d);

        Assert.All(points, point => Assert.Equal(50d, point.Y, precision: 6));
    }

    [Fact]
    public void PaddingKeepsThePlottedExtentOffTheCanvasEdges()
    {
        var points = PiqSeriesGeometry.Line([10m, 20m], 300d, 100d, padding: 10d);

        Assert.Equal(10d, points[1].Y, precision: 6);
        Assert.Equal(90d, points[0].Y, precision: 6);
    }

    [Fact]
    public void VolumeBarsAreProportionalToTheRecordedPeak()
    {
        var bars = PiqSeriesGeometry.VolumeBars([1000L, 500L, 0L], 300d, 100d);

        Assert.Equal(3, bars.Count);
        Assert.Equal(100d, bars[0].Height, precision: 6);
        Assert.Equal(50d, bars[1].Height, precision: 6);
        Assert.Equal(0d, bars[2].Height, precision: 6);

        // Bars sit on the baseline: the top edge plus the height is the bottom of the viewport.
        Assert.All(bars, bar => Assert.Equal(100d, bar.Y + bar.Height, precision: 6));
    }

    [Fact]
    public void ASeriesOfZeroVolumeDrawsFlatBarsRatherThanAnInfiniteOne()
    {
        var bars = PiqSeriesGeometry.VolumeBars([0L, 0L], 300d, 100d);

        Assert.All(bars, bar => Assert.Equal(0d, bar.Height, precision: 6));
        Assert.All(bars, bar => Assert.Equal(100d, bar.Y, precision: 6));
    }

    [Fact]
    public void BarsDoNotOverlapTheirNeighboursSlot()
    {
        var bars = PiqSeriesGeometry.VolumeBars([1L, 1L, 1L, 1L], 400d, 50d);

        // Four sessions across 400 units is a 100-unit slot, and the default fill is 70% of it.
        Assert.All(bars, bar => Assert.Equal(70d, bar.Width, precision: 6));
        Assert.Equal(15d, bars[0].X, precision: 6);
        Assert.Equal(385d, bars[3].X + bars[3].Width, precision: 6);

        for (var index = 1; index < bars.Count; index++)
        {
            Assert.True(bars[index].X >= bars[index - 1].X + bars[index - 1].Width);
        }
    }
}
