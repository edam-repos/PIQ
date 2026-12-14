using System.Globalization;

namespace PIQ.Client.Shared;

/// <summary>
/// One candlestick as the chart library receives it (<c>WI-0037</c>): the recorded session, its four recorded prices
/// and the recorded volume, with the direction flag the volume colour needs. Everything is passed through unchanged —
/// this type carries no average, no adjustment and no fill, because a number the platform did not record must not
/// appear on the chart (<c>DEC-035</c>, <c>DEC-070</c>).
/// </summary>
/// <param name="Time">Recorded session as a business day (<c>yyyy-MM-dd</c>), the library's own date format.</param>
/// <param name="Open">Recorded opening price.</param>
/// <param name="High">Recorded intraday high.</param>
/// <param name="Low">Recorded intraday low.</param>
/// <param name="Close">Recorded closing price.</param>
/// <param name="Volume">Recorded shares traded.</param>
/// <param name="IsUp">Whether the recorded close was at or above the recorded open, for the volume bar's tone.</param>
public readonly record struct PiqCandle(
    string Time,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume,
    bool IsUp);

/// <summary>
/// Turns the recorded bar series into the payload the candlestick chart draws (<c>WI-0037</c>).
/// </summary>
/// <remarks>
/// This is the only transformation the chart performs, and it is a projection rather than an analysis: one recorded
/// session in, one candle out, in the order the route returned them (oldest first). An empty series produces an empty
/// payload so the view can render a named absence instead of an axis, and a single session produces a single candle
/// rather than a trend. The moving-average line is <em>not</em> built here: it is computed on the platform and projected
/// unchanged by <see cref="PiqMovingAverageLine"/> (<c>DEC-070</c>, <c>DEC-078</c>).
/// </remarks>
public static class PiqCandleSeries
{
    /// <summary>The date format the chart library reads as a business day.</summary>
    public const string BusinessDayFormat = "yyyy-MM-dd";

    /// <summary>Formats a recorded session as the chart library's business day.</summary>
    /// <param name="tradingDate">Recorded session.</param>
    /// <returns>The session as <c>yyyy-MM-dd</c>, invariant culture.</returns>
    public static string BusinessDay(DateTime tradingDate) =>
        tradingDate.ToString(BusinessDayFormat, CultureInfo.InvariantCulture);

    /// <summary>Projects the recorded bars into candle payloads, oldest first.</summary>
    /// <param name="bars">Recorded bars as the route returned them.</param>
    /// <returns>One candle per recorded session; empty when nothing was recorded.</returns>
    public static IReadOnlyList<PiqCandle> From(IReadOnlyList<RecordedBar> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);

        if (bars.Count == 0)
        {
            return [];
        }

        var candles = new List<PiqCandle>(bars.Count);

        foreach (var bar in bars)
        {
            // Nothing is reordered, smoothed or derived: the candle is the recorded row.
            candles.Add(new PiqCandle(
                BusinessDay(bar.TradingDate),
                bar.Open,
                bar.High,
                bar.Low,
                bar.Close,
                bar.Volume,
                bar.Close >= bar.Open));
        }

        return candles;
    }
}

/// <summary>One point of the moving-average line as the chart library receives it (<c>WI-0102</c>).</summary>
/// <param name="Time">Recorded session as a business day (<c>yyyy-MM-dd</c>), the library's own date format.</param>
/// <param name="Value">The platform's mean for that session, exactly as served.</param>
public readonly record struct PiqAveragePoint(string Time, decimal Value);

/// <summary>
/// The platform's moving-average line as the chart draws it (<c>WI-0102</c>, <c>DEC-082</c>): the window's served label
/// and its points, projected one-to-one from the read.
/// </summary>
/// <remarks>
/// Nothing is averaged, resampled or filled here. The values are the platform's
/// (<see cref="RecordedMovingAveragePoint.Value"/>); a session the platform could not compute a point for is simply
/// absent, so the line starts where the platform's line starts (<c>DEC-080</c>). An absent section, or one with no
/// point, produces <c>null</c> — the explicit "no line" the interop draws rather than an empty series that could be
/// mistaken for a computed empty.
/// </remarks>
/// <param name="Label">The window's name as the platform reports it (<c>MA-50</c>).</param>
/// <param name="Points">The served points, oldest first.</param>
public sealed record PiqMovingAverageLine(string Label, IReadOnlyList<PiqAveragePoint> Points)
{
    /// <summary>Projects the served section into the chart payload, or <c>null</c> when there is no line to draw.</summary>
    /// <param name="movingAverage">The served moving-average section, when the read carried one.</param>
    /// <returns>The line payload, or <c>null</c> when no point was served.</returns>
    public static PiqMovingAverageLine? From(RecordedMovingAverage? movingAverage)
    {
        if (movingAverage is null || movingAverage.Points.Count == 0)
        {
            return null;
        }

        return new PiqMovingAverageLine(
            movingAverage.Label,
            movingAverage.Points
                .Select(point => new PiqAveragePoint(
                    PiqCandleSeries.BusinessDay(point.TradingDate),
                    point.Value))
                .ToArray());
    }
}

/// <summary>One recorded component of a return attribution, as the breakdown chart draws it (<c>WI-0037</c>).</summary>
/// <param name="Label">What the recorded column measures.</param>
/// <param name="Value">The recorded percentage, exactly as the platform recorded it.</param>
public sealed record PiqAttributionComponent(string Label, decimal Value);

/// <summary>
/// The recorded return decomposition as three labelled components (<c>WI-0037</c>). Each is the platform's own recorded
/// column; the total beside the chart is the platform's recorded total, never a sum this library adds up
/// (<c>DEC-035</c>, <c>DEC-044</c>).
/// </summary>
public static class PiqAttributionBreakdown
{
    /// <summary>Label of the recorded capital-gain component.</summary>
    public const string CapitalGainLabel = "Capital gain";

    /// <summary>Label of the recorded option-premium component.</summary>
    public const string PremiumIncomeLabel = "Option premium";

    /// <summary>Label of the recorded dividend component.</summary>
    public const string DividendLabel = "Dividends";

    /// <summary>Projects a recorded attribution into its three recorded components, in the platform's order.</summary>
    /// <param name="attribution">The recorded attribution.</param>
    /// <returns>The three recorded components.</returns>
    public static IReadOnlyList<PiqAttributionComponent> From(RecordedAttribution attribution)
    {
        ArgumentNullException.ThrowIfNull(attribution);

        return
        [
            new PiqAttributionComponent(CapitalGainLabel, attribution.CapitalGainReturn),
            new PiqAttributionComponent(PremiumIncomeLabel, attribution.PremiumIncomeReturn),
            new PiqAttributionComponent(DividendLabel, attribution.DividendReturn),
        ];
    }
}

/// <summary>One recorded column of the option chain a surface can plot (<c>WI-0038</c>).</summary>
public enum PiqSurfaceMeasure
{
    /// <summary>The recorded implied volatility.</summary>
    ImpliedVolatility,

    /// <summary>The recorded delta.</summary>
    Delta,

    /// <summary>The recorded gamma.</summary>
    Gamma,

    /// <summary>The recorded theta.</summary>
    Theta,

    /// <summary>The recorded vega.</summary>
    Vega,

    /// <summary>The recorded rho.</summary>
    Rho,
}

/// <summary>One recorded contract's value for the chosen measure (<c>WI-0038</c>).</summary>
/// <param name="Measure">Which recorded column is plotted.</param>
/// <param name="Contract">The recorded contract.</param>
/// <returns>The recorded value, unchanged.</returns>
public static class PiqSurfaceMeasureReader
{
    /// <summary>Reads the recorded value of one measure from one contract.</summary>
    /// <param name="measure">The recorded column to read.</param>
    /// <param name="contract">The recorded contract.</param>
    /// <returns>The recorded value, exactly as stored.</returns>
    public static decimal Read(PiqSurfaceMeasure measure, RecordedOptionContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return measure switch
        {
            PiqSurfaceMeasure.ImpliedVolatility => contract.ImpliedVolatility,
            PiqSurfaceMeasure.Delta => contract.Delta,
            PiqSurfaceMeasure.Gamma => contract.Gamma,
            PiqSurfaceMeasure.Theta => contract.Theta,
            PiqSurfaceMeasure.Vega => contract.Vega,
            PiqSurfaceMeasure.Rho => contract.Rho,
            _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, "Unknown surface measure."),
        };
    }

    /// <summary>The recorded column's name, for an axis or a legend.</summary>
    /// <param name="measure">The recorded column.</param>
    /// <returns>The name the panel shows.</returns>
    public static string Name(PiqSurfaceMeasure measure) => measure switch
    {
        PiqSurfaceMeasure.ImpliedVolatility => "Implied volatility",
        PiqSurfaceMeasure.Delta => "Delta",
        PiqSurfaceMeasure.Gamma => "Gamma",
        PiqSurfaceMeasure.Theta => "Theta",
        PiqSurfaceMeasure.Vega => "Vega",
        PiqSurfaceMeasure.Rho => "Rho",
        _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, "Unknown surface measure."),
    };
}

/// <summary>
/// The grid a volatility surface or a Greeks heatmap plots (<c>WI-0038</c>): one recorded strike per column, one
/// recorded expiration per row, and the recorded value of one measure in each cell.
/// </summary>
/// <remarks>
/// This is placement, not interpolation. A cell the platform recorded no contract for stays <c>null</c> — a visible
/// gap, never a zero and never a value borrowed from a neighbour — and the count of recorded cells travels beside the
/// grid so "the surface is half empty" is legible rather than implied. Where two recorded contracts land in the same
/// cell (a duplicate row for the same strike, expiration and option type) the last recorded one is plotted and the
/// collision is counted rather than silently averaged.
/// </remarks>
/// <param name="Strikes">Recorded strikes, ascending, one per column.</param>
/// <param name="Expirations">Recorded expirations, ascending, one per row.</param>
/// <param name="Values">Row-major grid: <c>Values[row][column]</c>, <c>null</c> where nothing was recorded.</param>
/// <param name="RecordedCells">How many cells carry a recorded value.</param>
/// <param name="Collisions">How many recorded contracts shared a cell with another.</param>
/// <param name="Measured">The recorded column the grid was built from.</param>
public sealed record PiqSurfaceGrid(
    IReadOnlyList<decimal> Strikes,
    IReadOnlyList<DateTime> Expirations,
    IReadOnlyList<IReadOnlyList<decimal?>> Values,
    int RecordedCells,
    int Collisions,
    PiqSurfaceMeasure Measured)
{
    /// <summary>Whether the chain recorded enough contracts to plot more than a single cell.</summary>
    public bool IsPlottable => RecordedCells > 0;

    /// <summary>
    /// Builds the grid for one option type from the recorded chain.
    /// </summary>
    /// <param name="contracts">The recorded contracts.</param>
    /// <param name="optionType">The recorded option type to plot ("Call" or "Put").</param>
    /// <param name="measure">The recorded column to plot.</param>
    /// <returns>The grid, empty when the chain holds no contract of that type.</returns>
    public static PiqSurfaceGrid From(
        IReadOnlyList<RecordedOptionContract> contracts,
        string optionType,
        PiqSurfaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(optionType);

        var selected = contracts
            .Where(contract => string.Equals(contract.OptionType, optionType, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (selected.Length == 0)
        {
            return new PiqSurfaceGrid([], [], [], 0, 0, measure);
        }

        var strikes = selected.Select(contract => contract.Strike).Distinct().Order().ToArray();
        var expirations = selected
            .Select(contract => contract.ExpirationDate.Date)
            .Distinct()
            .Order()
            .ToArray();

        var strikeIndex = strikes
            .Select((strike, index) => (strike, index))
            .ToDictionary(entry => entry.strike, entry => entry.index);
        var expirationIndex = expirations
            .Select((expiration, index) => (expiration, index))
            .ToDictionary(entry => entry.expiration, entry => entry.index);

        var cells = new decimal?[expirations.Length][];
        for (var row = 0; row < cells.Length; row++)
        {
            cells[row] = new decimal?[strikes.Length];
        }

        var collisions = 0;

        foreach (var contract in selected)
        {
            var column = strikeIndex[contract.Strike];
            var row = expirationIndex[contract.ExpirationDate.Date];

            if (cells[row][column] is not null)
            {
                // Two recorded rows claim one cell. Plot the last one and say so; averaging them would be a number the
                // platform never recorded.
                collisions++;
            }

            cells[row][column] = PiqSurfaceMeasureReader.Read(measure, contract);
        }

        var recordedCells = cells.Sum(row => row.Count(cell => cell is not null));

        return new PiqSurfaceGrid(
            strikes,
            expirations,
            cells.Select(row => (IReadOnlyList<decimal?>)row).ToArray(),
            recordedCells,
            collisions,
            measure);
    }
}

/// <summary>
/// One measured point the cup-and-handle overlay draws (<c>WAVE-4.10</c>, <c>WI-0260</c>): the recorded session and the price
/// the detector measured at it, with the kind of point it is.
/// </summary>
/// <param name="Time">Recorded session as the chart library's business day.</param>
/// <param name="Value">The measured price, exactly as served.</param>
/// <param name="Kind"><c>rimLeft</c>, <c>bottom</c>, <c>rimRight</c> or <c>handleLow</c>.</param>
public readonly record struct PiqOverlayPoint(string Time, decimal Value, string Kind);

/// <summary>One horizontal level the overlay draws (<c>WAVE-4.10</c>): the pivot or the pattern's projected target.</summary>
/// <param name="Value">The level, exactly as served.</param>
/// <param name="Label">The label the level carries.</param>
/// <param name="Kind"><c>pivot</c> or <c>target</c>.</param>
public readonly record struct PiqOverlayLine(decimal Value, string Label, string Kind);

/// <summary>
/// The cup-and-handle overlay as the chart receives it (<c>WAVE-4.10</c>): the state, the rule set that measured it, the points
/// and the levels — all of them served, none of them computed here.
/// </summary>
/// <param name="State">The served state.</param>
/// <param name="Label">The label that names the state and the rule set.</param>
/// <param name="Points">The measured points, oldest first.</param>
/// <param name="Lines">The pivot and the projected target.</param>
public sealed record PiqCupAndHandleOverlay(
    string State,
    string Label,
    IReadOnlyList<PiqOverlayPoint> Points,
    IReadOnlyList<PiqOverlayLine> Lines);

/// <summary>
/// Projects the served detection into the overlay the chart draws (<c>WAVE-4.10</c>, <c>WI-0260</c>, <c>DEC-035</c>).
/// </summary>
/// <remarks>
/// <b>Bind, do not compute.</b> Every point is a session and a price the detection served, and every level is the pivot or the
/// target it served. A detection that is not a pattern — <c>NotAPattern</c> or a named absence — produces <c>null</c>, so the
/// chart draws nothing rather than a shape nobody measured.
/// </remarks>
public static class PiqCupAndHandleOverlayProjection
{
    /// <summary>The overlay for one detection, or <c>null</c> when there is no pattern to draw.</summary>
    /// <param name="detection">The served detection, or <c>null</c> when none was read.</param>
    /// <returns>The overlay, or <c>null</c>.</returns>
    public static PiqCupAndHandleOverlay? From(CupAndHandleDetection? detection)
    {
        if (detection is not { Geometry: { } geometry } || !detection.IsPattern)
        {
            return null;
        }

        var points = new List<PiqOverlayPoint>(4)
        {
            new(PiqCandleSeries.BusinessDay(geometry.RimLeftSession), geometry.RimLeft, "rimLeft"),
            new(PiqCandleSeries.BusinessDay(geometry.BottomSession), geometry.Bottom, "bottom"),
            new(PiqCandleSeries.BusinessDay(geometry.RimRightSession), geometry.RimRight, "rimRight"),
        };

        if (geometry is { HandleLow: { } handleLow, HandleLowSession: { } handleSession })
        {
            points.Add(new(PiqCandleSeries.BusinessDay(handleSession), handleLow, "handleLow"));
        }

        // The library wants one point per time and ascending order; the measured points are already in session order and a
        // duplicated session keeps the first measurement rather than drawing two points on one candle.
        var ordered = points
            .OrderBy(point => point.Time, StringComparer.Ordinal)
            .GroupBy(point => point.Time, StringComparer.Ordinal)
            .Select(group => group.First())
            .ToArray();

        var lines = new List<PiqOverlayLine>(2)
        {
            new(geometry.Pivot, "Pivot (the right rim's high)", "pivot"),
        };

        if (detection.Projections?.Target is { } target)
        {
            lines.Add(new(target, "Pattern target (pivot + depth)", "target"));
        }

        return new(
            detection.State,
            $"{detection.State} · {detection.RuleSetIdentity} v{detection.RuleSetVersion}",
            ordered,
            lines);
    }
}
