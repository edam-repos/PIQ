using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>One point of the platform's moving-average line (<c>WI-0102</c>).</summary>
/// <remarks>
/// A point is computable only where a full window of recorded closes sits behind it (<c>DEC-080</c>). It travels with the
/// evidence it was computed from — the first and last recorded session the window read, how many recorded sessions it
/// spanned, and a digest of exactly those closes and sessions — so a reader can check the number against the bars
/// without the platform having stored the result (<c>DEC-078</c>, <c>DEC-039</c>).
/// </remarks>
/// <param name="TradingDate">Recorded session the point is plotted on: the window's newest session.</param>
/// <param name="Value">Mean of the window's recorded closes, rounded to four decimal places, away from zero.</param>
/// <param name="WindowFirstSession">Recorded session of the oldest bar in the window.</param>
/// <param name="WindowLastSession">Recorded session of the newest bar in the window (equal to <paramref name="TradingDate"/>).</param>
/// <param name="WindowSessions">How many recorded sessions the window spanned; always the window size.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the window number and the window's sessions and closes.</param>
public sealed record RecordedMovingAveragePoint(
    DateTime TradingDate,
    decimal Value,
    DateTime WindowFirstSession,
    DateTime WindowLastSession,
    int WindowSessions,
    string EvidenceFingerprint);

/// <summary>
/// The moving-average series the platform computes over one opportunity's recorded bars (<c>WI-0102</c>), with the
/// window it read and the count it could compute.
/// </summary>
/// <remarks>
/// An uncomputable point is <b>absent</b>: the line starts at the first session with a full window behind it and never
/// earlier, and there is no zero and no interpolation anywhere (<c>DEC-080</c>). <see cref="Note"/> says why a line is
/// short or missing; it is <c>null</c> when every session the calculator was given carries a point.
/// </remarks>
/// <param name="Window">Number of recorded sessions each point averages, already clamped to the platform's bounds.</param>
/// <param name="Label">The window's name as the platform reports it (<c>MA-50</c>), for the chart's label (<c>DEC-079</c>).</param>
/// <param name="SessionsRead">How many recorded sessions the calculator was given.</param>
/// <param name="ComputablePoints">How many points the given sessions could support.</param>
/// <param name="Points">The computable points, oldest first.</param>
/// <param name="Note">Why the line is short or absent, or <c>null</c> when every given session has a point.</param>
public sealed record RecordedMovingAverageSeries(
    int Window,
    string Label,
    int SessionsRead,
    int ComputablePoints,
    IReadOnlyList<RecordedMovingAveragePoint> Points,
    string? Note);

/// <summary>The bounds of a moving-average window (<c>DEC-079</c>).</summary>
public static class MovingAverageWindows
{
    /// <summary>Recorded sessions the platform averages when the caller names no window.</summary>
    public const int Default = 50;

    /// <summary>Shortest window the platform serves: one session is a close, not an average.</summary>
    public const int Minimum = 2;

    /// <summary>Longest window the platform serves: longer than the bounded read cannot be filled.</summary>
    public const int Maximum = 200;

    /// <summary>Clamps a requested window into the served bounds.</summary>
    /// <param name="window">Requested window.</param>
    /// <returns>The window the platform will serve.</returns>
    public static int Clamp(int window) => Math.Clamp(window, Minimum, Maximum);

    /// <summary>The name of a window, as it travels on the wire and on the chart's label.</summary>
    /// <param name="window">A window already clamped by <see cref="Clamp"/>; <see cref="MovingAverageSeriesCalculator.Compute"/> does that.</param>
    /// <returns><c>MA-{window}</c>, invariant culture.</returns>
    public static string Name(int window) =>
        string.Create(CultureInfo.InvariantCulture, $"MA-{window}");
}

/// <summary>
/// Computes the platform's moving average over recorded bars in one pure function (<c>WI-0102</c>, <c>DEC-078</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>It is the platform's arithmetic, not the browser's.</b> Averaging recorded closes in the client is the arithmetic
/// <c>DEC-035</c> forbids; this function exists so the number a chart draws is one the platform can reproduce from the
/// rows it read (<c>DEC-070</c>).
/// </para>
/// <para>
/// <b>The window is a number of recorded sessions, not of calendar days.</b> A missing session therefore widens the
/// calendar span a window covers and is visible in each point's first and last session; it never voids a point and is
/// never interpolated across (<c>DEC-080</c>).
/// </para>
/// <para>
/// <b>The leading gap is the only absence this function produces.</b> Points before index <c>window - 1</c> do not
/// exist; a series shorter than the window produces no points at all and a note that names the shortfall.
/// </para>
/// </remarks>
public static class MovingAverageSeriesCalculator
{
    /// <summary>Decimal places a point's value is rounded to before it is served.</summary>
    public const int ValueScale = 4;

    /// <summary>Computes the moving-average series over the bars of one recorded series, oldest first.</summary>
    /// <param name="series">Recorded bars of one opportunity, oldest first, as the repository returned them.</param>
    /// <param name="window">Requested window; clamped into <see cref="MovingAverageWindows.Minimum"/>…<see cref="MovingAverageWindows.Maximum"/>.</param>
    /// <returns>The computable points and, when the line is short or absent, the reason.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is null.</exception>
    public static RecordedMovingAverageSeries Compute(
        RecordedBarSeries series,
        int window = MovingAverageWindows.Default)
    {
        ArgumentNullException.ThrowIfNull(series);

        var size = MovingAverageWindows.Clamp(window);
        var label = MovingAverageWindows.Name(size);
        var bars = series.Bars;

        if (bars.Count < size)
        {
            return new RecordedMovingAverageSeries(
                size,
                label,
                bars.Count,
                0,
                [],
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{bars.Count} recorded session(s) are held, and a {label} point needs {size} recorded closes behind it, so no line is drawn. The line would start at session {size} of the recorded series."));
        }

        var points = new RecordedMovingAveragePoint[bars.Count - size + 1];
        var runningTotal = 0m;

        for (var index = 0; index < bars.Count; index++)
        {
            if (index >= size)
            {
                runningTotal -= bars[index - size].Close;
            }

            runningTotal += bars[index].Close;

            if (index < size - 1)
            {
                continue;
            }

            var first = bars[index - size + 1];
            var last = bars[index];

            points[index - size + 1] = new RecordedMovingAveragePoint(
                last.TradingDate,
                Math.Round(runningTotal / size, ValueScale, MidpointRounding.AwayFromZero),
                first.TradingDate,
                last.TradingDate,
                size,
                Fingerprint(size, bars, index - size + 1, index));
        }

        return new RecordedMovingAverageSeries(
            size,
            label,
            bars.Count,
            points.Length,
            points,
            null);
    }

    /// <summary>
    /// Digest of exactly the evidence one point was computed from: the window size and the window's sessions and
    /// closes. The clock is deliberately absent, so the same rows hash the same tomorrow (<c>DEC-039</c>).
    /// </summary>
    private static string Fingerprint(int window, IReadOnlyList<TradeBar> bars, int first, int last)
    {
        var builder = new StringBuilder();

        builder.Append(CultureInfo.InvariantCulture, $"ma|{window};");

        for (var index = first; index <= last; index++)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{bars[index].TradingDate:yyyy-MM-dd}|{bars[index].Close.ToString(CultureInfo.InvariantCulture)};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
