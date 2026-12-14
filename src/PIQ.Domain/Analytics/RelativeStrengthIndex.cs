namespace PIQ.Domain.Analytics;

/// <summary>
/// The 14-session relative strength index over recorded closes (<c>WAVE-4.11</c>, <c>WI-0262</c>, <c>D11</c>): Wilder's
/// smoothing, computed once on the platform so the board binds a number and the browser computes none (<c>DEC-035</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>One number, one definition.</b> The index is seeded with the mean gain and loss over the first <see cref="Period"/>
/// changes and smoothed thereafter; a series with fewer changes than the period has no index at all, which the caller serves as
/// a named absence rather than a default.
/// </para>
/// <para>
/// <b>Its edges are stated.</b> No loss over the window is <b>100</b>; no gain and no loss is <b>50</b> — the reading a flat
/// series gives, chosen here so a frozen price is "neither overbought nor oversold" rather than "overbought".
/// </para>
/// </remarks>
public static class RelativeStrengthIndexCalculator
{
    /// <summary>The window the index is defined over.</summary>
    public const int Period = 14;

    /// <summary>Decimal places a served index carries.</summary>
    public const int DecimalPlaces = 4;

    /// <summary>Computes the index over the closes, oldest first.</summary>
    /// <param name="closes">Recorded closes, oldest first.</param>
    /// <param name="period">Window, 2 or more; <see cref="Period"/> when omitted.</param>
    /// <returns>The index, or <c>null</c> when the series is too short to carry one.</returns>
    public static decimal? Compute(IReadOnlyList<decimal> closes, int period = Period)
    {
        ArgumentNullException.ThrowIfNull(closes);

        if (period < 2 || closes.Count <= period)
        {
            return null;
        }

        var gain = 0m;
        var loss = 0m;

        for (var index = 1; index <= period; index++)
        {
            var change = closes[index] - closes[index - 1];

            if (change > 0m)
            {
                gain += change;
            }
            else
            {
                loss -= change;
            }
        }

        var averageGain = gain / period;
        var averageLoss = loss / period;

        for (var index = period + 1; index < closes.Count; index++)
        {
            var change = closes[index] - closes[index - 1];

            averageGain = ((averageGain * (period - 1)) + (change > 0m ? change : 0m)) / period;
            averageLoss = ((averageLoss * (period - 1)) + (change < 0m ? -change : 0m)) / period;
        }

        if (averageLoss == 0m)
        {
            return averageGain == 0m ? 50m : 100m;
        }

        var relativeStrength = averageGain / averageLoss;

        return Math.Round(100m - (100m / (1m + relativeStrength)), DecimalPlaces, MidpointRounding.AwayFromZero);
    }
}
