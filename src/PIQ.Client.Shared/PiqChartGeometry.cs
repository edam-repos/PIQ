using System.Globalization;

namespace PIQ.Client.Shared;

/// <summary>One point in an SVG user-space coordinate system.</summary>
/// <param name="X">Horizontal coordinate.</param>
/// <param name="Y">Vertical coordinate, increasing downward as SVG does.</param>
public readonly record struct PiqPoint(double X, double Y);

/// <summary>One volume bar: where it starts, how wide it is and how tall the recorded volume made it.</summary>
/// <param name="X">Left edge of the bar.</param>
/// <param name="Y">Top edge of the bar.</param>
/// <param name="Width">Bar width in user units.</param>
/// <param name="Height">Bar height in user units, proportional to the recorded volume.</param>
public readonly record struct PiqBar(double X, double Y, double Width, double Height);

/// <summary>
/// The geometry of the MOIF radar (<c>WI-0036</c> zone 4, <c>DEC-063</c>): where each dimension's axis sits and where a
/// recorded sub-score puts its vertex.
/// </summary>
/// <remarks>
/// This is the only arithmetic the radar performs, and it is geometry rather than analysis: an angle is the
/// dimension's position in the platform's own order, and a radius is the recorded sub-score mapped linearly onto the
/// canvas. Nothing here averages, weights or normalises — the composite plotted beside the radar is the API's number
/// (<c>DEC-035</c>, <c>DEC-042</c>). It lives in the package-free library so it can be unit-tested without a browser
/// (<c>DEC-066</c>).
/// </remarks>
public static class PiqRadarGeometry
{
    /// <summary>Angle of one dimension's axis, in degrees, starting at the top and turning clockwise.</summary>
    /// <param name="index">Zero-based position of the dimension in the platform's order.</param>
    /// <param name="count">Number of dimensions on the radar.</param>
    /// <returns>The axis angle in degrees.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index or the count is outside the radar.</exception>
    public static double AngleDegrees(int index, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);

        return -90d + (360d * index / count);
    }

    /// <summary>Converts a recorded sub-score into the fraction of the radius it plots at.</summary>
    /// <param name="score">Recorded sub-score in 0–100.</param>
    /// <returns>The fraction, clamped to the scale the score belongs to.</returns>
    public static double Scale(decimal score) => (double)Math.Clamp(score, 0m, 100m) / 100d;

    /// <summary>A point on a circle around the centre.</summary>
    /// <param name="centerX">Centre horizontal coordinate.</param>
    /// <param name="centerY">Centre vertical coordinate.</param>
    /// <param name="radius">Distance from the centre.</param>
    /// <param name="angleDegrees">Angle in degrees, 0 pointing right.</param>
    /// <returns>The point.</returns>
    public static PiqPoint OnCircle(double centerX, double centerY, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180d;

        return new PiqPoint(
            centerX + (radius * Math.Cos(radians)),
            centerY + (radius * Math.Sin(radians)));
    }

    /// <summary>The outer end of one dimension's axis.</summary>
    /// <param name="index">Zero-based position of the dimension.</param>
    /// <param name="count">Number of dimensions on the radar.</param>
    /// <param name="centerX">Centre horizontal coordinate.</param>
    /// <param name="centerY">Centre vertical coordinate.</param>
    /// <param name="radius">Canvas radius.</param>
    /// <returns>The axis endpoint.</returns>
    public static PiqPoint AxisEnd(int index, int count, double centerX, double centerY, double radius) =>
        OnCircle(centerX, centerY, radius, AngleDegrees(index, count));

    /// <summary>
    /// The vertex of one recorded sub-score: its recorded angle, its recorded radius.
    /// </summary>
    /// <param name="index">Zero-based position of the dimension.</param>
    /// <param name="count">Number of dimensions on the radar.</param>
    /// <param name="score">The recorded sub-score.</param>
    /// <param name="centerX">Centre horizontal coordinate.</param>
    /// <param name="centerY">Centre vertical coordinate.</param>
    /// <param name="radius">Canvas radius.</param>
    /// <returns>The vertex to plot for that recorded score.</returns>
    public static PiqPoint Vertex(
        int index,
        int count,
        decimal score,
        double centerX,
        double centerY,
        double radius) =>
        OnCircle(centerX, centerY, radius * Scale(score), AngleDegrees(index, count));

    /// <summary>The grid ring a radar draws at a fraction of the canvas radius.</summary>
    /// <param name="count">Number of dimensions on the radar.</param>
    /// <param name="centerX">Centre horizontal coordinate.</param>
    /// <param name="centerY">Centre vertical coordinate.</param>
    /// <param name="radius">Radius of the ring.</param>
    /// <returns>The ring's vertices, in dimension order.</returns>
    public static IReadOnlyList<PiqPoint> Ring(int count, double centerX, double centerY, double radius)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        return Enumerable.Range(0, count)
            .Select(index => OnCircle(centerX, centerY, radius, AngleDegrees(index, count)))
            .ToArray();
    }

    /// <summary>
    /// Contiguous runs of available dimensions. A radar joins only the vertices it actually has: an unavailable
    /// dimension breaks the outline into a second run instead of being plotted at the centre, which is what makes the
    /// gap visible rather than filling it with a zero (<c>DEC-035</c>, <c>DEC-044</c>).
    /// </summary>
    /// <param name="availability">One flag per dimension, in dimension order.</param>
    /// <returns>The index runs of consecutive available dimensions; empty when nothing is available.</returns>
    public static IReadOnlyList<IReadOnlyList<int>> AvailableRuns(IReadOnlyList<bool> availability)
    {
        ArgumentNullException.ThrowIfNull(availability);

        var runs = new List<IReadOnlyList<int>>();
        var current = new List<int>();

        for (var index = 0; index < availability.Count; index++)
        {
            if (availability[index])
            {
                current.Add(index);
                continue;
            }

            if (current.Count > 0)
            {
                runs.Add(current);
                current = [];
            }
        }

        if (current.Count > 0)
        {
            runs.Add(current);
        }

        return runs;
    }

    /// <summary>Formats points as an SVG <c>points</c> attribute.</summary>
    /// <param name="points">Points to format.</param>
    /// <returns>The attribute value, invariant-culture.</returns>
    public static string ToPoints(IReadOnlyList<PiqPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        return string.Join(
            ' ',
            points.Select(point => string.Create(CultureInfo.InvariantCulture, $"{point.X:0.##},{point.Y:0.##}")));
    }
}

/// <summary>
/// The geometry of the recorded price and volume panel (<c>WI-0036</c> zone 3, <c>DEC-063</c>): the polyline a series
/// of recorded closes draws, and the height each recorded volume gets.
/// </summary>
/// <remarks>
/// Both maps are linear over the values the platform recorded — the extent of the series is its own extent, not a
/// computed statistic, and session spacing is by position because one bar is one recorded session. An empty series
/// produces nothing at all rather than a flat line at zero, and a single session produces one point, so the view can
/// render "one recorded session" honestly instead of pretending to draw a trend.
/// </remarks>
public static class PiqSeriesGeometry
{
    /// <summary>Maps recorded values into a viewport, oldest first, left to right.</summary>
    /// <param name="values">Recorded values, oldest first.</param>
    /// <param name="width">Viewport width in user units.</param>
    /// <param name="height">Viewport height in user units.</param>
    /// <param name="padding">Space kept above and below the plotted extent.</param>
    /// <returns>One point per recorded value; empty when there is nothing recorded.</returns>
    public static IReadOnlyList<PiqPoint> Line(
        IReadOnlyList<decimal> values,
        double width,
        double height,
        double padding = 0d)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        ArgumentOutOfRangeException.ThrowIfNegative(padding);

        if (values.Count == 0)
        {
            return [];
        }

        var minimum = values.Min();
        var maximum = values.Max();
        var span = maximum - minimum;
        var top = padding;
        var bottom = Math.Max(padding, height - padding);

        if (values.Count == 1)
        {
            // One recorded session is one point, centred: drawing it at either edge would imply a trend it has not got.
            var y = span == 0m ? (height / 2d) : bottom;
            return [new PiqPoint(width / 2d, y)];
        }

        var step = width / (values.Count - 1);
        var points = new List<PiqPoint>(values.Count);

        for (var index = 0; index < values.Count; index++)
        {
            var fraction = span == 0m ? 0.5d : (double)((values[index] - minimum) / span);
            var y = span == 0m
                ? height / 2d
                : bottom - (fraction * (bottom - top));

            points.Add(new PiqPoint(index * step, y));
        }

        return points;
    }

    /// <summary>Maps recorded volumes into bars across a viewport, oldest first, left to right.</summary>
    /// <param name="volumes">Recorded volumes, oldest first.</param>
    /// <param name="width">Viewport width in user units.</param>
    /// <param name="height">Viewport height in user units.</param>
    /// <param name="slotFill">Fraction of each slot the bar fills, between 0 and 1.</param>
    /// <returns>One bar per recorded volume; empty when there is nothing recorded.</returns>
    public static IReadOnlyList<PiqBar> VolumeBars(
        IReadOnlyList<long> volumes,
        double width,
        double height,
        double slotFill = 0.7d)
    {
        ArgumentNullException.ThrowIfNull(volumes);
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(slotFill);

        if (volumes.Count == 0)
        {
            return [];
        }

        var peak = volumes.Max();
        var slot = width / volumes.Count;
        var barWidth = slot * Math.Min(slotFill, 1d);
        var offset = (slot - barWidth) / 2d;
        var bars = new List<PiqBar>(volumes.Count);

        for (var index = 0; index < volumes.Count; index++)
        {
            var barHeight = peak <= 0
                ? 0d
                : (double)volumes[index] / peak * height;

            bars.Add(new PiqBar(
                (index * slot) + offset,
                height - barHeight,
                barWidth,
                barHeight));
        }

        return bars;
    }

    /// <summary>Formats points as an SVG <c>points</c> attribute.</summary>
    /// <param name="points">Points to format.</param>
    /// <returns>The attribute value, invariant-culture.</returns>
    public static string ToPoints(IReadOnlyList<PiqPoint> points) => PiqRadarGeometry.ToPoints(points);
}
