using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the geometry the MOIF radar draws (<c>WI-0036</c> zone 4, <c>DEC-063</c>, <c>DEC-066</c>): a recorded
/// sub-score maps to a radius, a dimension's position maps to its angle, and an unavailable dimension leaves a gap
/// rather than being plotted at the centre as a zero. These are the arithmetic mistakes a hand-drawn chart actually
/// makes, so they are pinned here instead of being asserted by eye in a browser nobody can open in this session.
/// </summary>
public sealed class PiqRadarGeometryTests
{
    private const double Center = 160d;
    private const double Radius = 100d;

    [Fact]
    public void TheFirstDimensionPointsStraightUpAndTheSeventhIsEvenlySpacedFromIt()
    {
        var angles = Enumerable.Range(0, 7).Select(index => PiqRadarGeometry.AngleDegrees(index, 7)).ToArray();

        Assert.Equal(-90d, angles[0], precision: 6);

        // Seven dimensions means 360/7 between neighbours, all the way round.
        for (var index = 1; index < angles.Length; index++)
        {
            Assert.Equal(360d / 7d, angles[index] - angles[index - 1], precision: 6);
        }
    }

    [Fact]
    public void ARecordedScoreSetsTheRadiusAndAFullScoreReachesTheOuterRing()
    {
        var full = PiqRadarGeometry.Vertex(0, 7, 100m, Center, Center, Radius);
        var half = PiqRadarGeometry.Vertex(0, 7, 50m, Center, Center, Radius);
        var none = PiqRadarGeometry.Vertex(0, 7, 0m, Center, Center, Radius);

        Assert.Equal(Center, full.X, precision: 6);
        Assert.Equal(Center - Radius, full.Y, precision: 6);

        Assert.Equal(Center, half.X, precision: 6);
        Assert.Equal(Center - (Radius / 2d), half.Y, precision: 6);

        // A recorded zero is a recorded zero: it plots at the centre because the platform measured nothing good, which
        // is a different fact from a dimension it could not measure at all.
        Assert.Equal(Center, none.X, precision: 6);
        Assert.Equal(Center, none.Y, precision: 6);
    }

    [Fact]
    public void AScoreOutsideTheScaleIsClampedToTheCanvas()
    {
        var below = PiqRadarGeometry.Vertex(3, 7, -20m, Center, Center, Radius);
        var above = PiqRadarGeometry.Vertex(3, 7, 140m, Center, Center, Radius);
        var topOfScale = PiqRadarGeometry.Vertex(3, 7, 100m, Center, Center, Radius);

        Assert.Equal(0d, PiqRadarGeometry.Scale(-20m), precision: 6);
        Assert.Equal(1d, PiqRadarGeometry.Scale(140m), precision: 6);
        Assert.Equal(topOfScale.X, above.X, precision: 6);
        Assert.Equal(topOfScale.Y, above.Y, precision: 6);
        Assert.Equal(Center, below.X, precision: 6);
        Assert.Equal(Center, below.Y, precision: 6);
    }

    [Fact]
    public void AMissingDimensionBreaksTheOutlineInsteadOfClosingThroughTheCentre()
    {
        bool[] availability = [true, true, false, true, false, false, true];

        var runs = PiqRadarGeometry.AvailableRuns(availability);

        Assert.Equal(3, runs.Count);
        Assert.Equal(new[] { 0, 1 }, runs[0]);
        Assert.Equal(new[] { 3 }, runs[1]);
        Assert.Equal(new[] { 6 }, runs[2]);
    }

    [Fact]
    public void ADimensionThatCannotBeScoredContributesNoOutlineAtAll()
    {
        Assert.Empty(PiqRadarGeometry.AvailableRuns([false, false, false, false, false, false, false]));
        Assert.Empty(PiqRadarGeometry.AvailableRuns([]));
        Assert.Single(PiqRadarGeometry.AvailableRuns([true, true, true, true, true, true, true]));
    }

    [Fact]
    public void EachGridRingHasOneVertexPerDimension()
    {
        var ring = PiqRadarGeometry.Ring(7, Center, Center, Radius);

        Assert.Equal(7, ring.Count);
        Assert.All(
            ring,
            point => Assert.Equal(Radius, Math.Sqrt(Math.Pow(point.X - Center, 2) + Math.Pow(point.Y - Center, 2)), precision: 6));
    }

    [Fact]
    public void PointsAreFormattedInvariantlyForTheSvgAttribute()
    {
        var points = PiqRadarGeometry.ToPoints([new PiqPoint(1.5, 2.25), new PiqPoint(-3, 0)]);

        Assert.Equal("1.5,2.25 -3,0", points);
    }
}
