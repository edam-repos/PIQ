using System.Globalization;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The arithmetic every MOIF dimension shares: clamping to the 0–100 band, mapping an observed value onto that
/// band, and combining components whose availability differs. Keeping it in one place is what makes two
/// dimensions comparable — the same input means the same score whichever dimension reads it (WI-0024).
/// </summary>
internal static class MoifScoring
{
    /// <summary>Clamps a score to the normalised 0–100 band.</summary>
    /// <param name="value">Raw score.</param>
    /// <returns>The score inside the band.</returns>
    public static decimal Clamp(decimal value) => Math.Clamp(value, 0m, 100m);

    /// <summary>Rounds a score to two decimals, as every persisted score in the platform is rounded.</summary>
    /// <param name="value">Raw value.</param>
    /// <returns>The value to two decimals.</returns>
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Maps an observed value onto 0–100 across a documented band: <paramref name="floor"/> scores zero and
    /// <paramref name="ceiling"/> scores 100, linearly, clamped outside the band. A band whose ceiling is not
    /// above its floor is a programming error, not a score, so it throws.
    /// </summary>
    /// <param name="value">Observed value.</param>
    /// <param name="floor">Value that scores zero.</param>
    /// <param name="ceiling">Value that scores 100.</param>
    /// <returns>The normalised contribution.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ceiling"/> is not above <paramref name="floor"/>.</exception>
    public static decimal Scale(decimal value, decimal floor, decimal ceiling)
    {
        if (ceiling <= floor)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ceiling),
                ceiling,
                "The scoring band's ceiling must be above its floor.");
        }

        return Clamp((value - floor) / (ceiling - floor) * 100m);
    }

    /// <summary>
    /// Weighted mean over the components that are available, renormalising the weights onto what was actually
    /// recorded. An absent component therefore neither helps nor hurts: it removes its weight from the
    /// denominator instead of contributing a zero that would read as "measured and found wanting".
    /// </summary>
    /// <param name="components">Weight and score pairs; a null score is an unavailable component.</param>
    /// <returns>The weighted mean, or <c>null</c> when no component was available.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="components"/> is null.</exception>
    public static decimal? WeightedMean(params (decimal Weight, decimal? Score)[] components)
    {
        ArgumentNullException.ThrowIfNull(components);

        var totalWeight = 0m;
        var total = 0m;

        foreach (var (weight, score) in components)
        {
            if (score is null || weight <= 0m)
            {
                continue;
            }

            totalWeight += weight;
            total += weight * score.Value;
        }

        return totalWeight <= 0m ? null : Round(total / totalWeight);
    }

    /// <summary>Formats a value for an evidence line.</summary>
    /// <param name="value">Value to format.</param>
    /// <returns>The value to two decimals, invariant culture.</returns>
    public static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Formats a value that may not be computable.</summary>
    /// <param name="value">Value to format.</param>
    /// <returns>The value to two decimals, or <c>n/a</c>.</returns>
    public static string Format(decimal? value) => value is null ? "n/a" : Format(value.Value);

    /// <summary>
    /// Population standard deviation of a sample of recorded observations. Fewer than two observations has no
    /// dispersion to measure, so the answer is zero — the caller decides whether that means "perfectly stable" or
    /// "not measurable", because those are different statements.
    /// </summary>
    /// <param name="values">Observations, in any order.</param>
    /// <returns>The population standard deviation, rounded to two decimals.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
    public static decimal StandardDeviation(IReadOnlyList<decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count < 2)
        {
            return 0m;
        }

        var mean = values.Average();
        var sumOfSquares = values.Sum(value => (value - mean) * (value - mean));

        return Round((decimal)Math.Sqrt((double)(sumOfSquares / values.Count)));
    }

    /// <summary>
    /// Annualised standard deviation of daily returns, in percent, from a close series. The conventional
    /// <c>sqrt(252)</c> scaling is used; fewer than two observations returns zero.
    /// </summary>
    /// <param name="closes">Closing prices, oldest first.</param>
    /// <returns>Annualised volatility in percent, rounded to two decimals.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="closes"/> is null.</exception>
    public static decimal AnnualisedVolatility(IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        var returns = new List<decimal>(Math.Max(0, closes.Count - 1));
        for (var index = 1; index < closes.Count; index++)
        {
            if (closes[index - 1] <= 0m)
            {
                continue;
            }

            returns.Add(closes[index] / closes[index - 1] - 1m);
        }

        if (returns.Count < 2)
        {
            return 0m;
        }

        return Round(StandardDeviation(returns) * (decimal)Math.Sqrt(252d) * 100m);
    }

    /// <summary>
    /// Largest peak-to-trough decline of a close series, as a positive percentage. The measure is the drawdown an
    /// investor holding from the peak would have suffered, not the distance from the series' highest point.
    /// </summary>
    /// <param name="closes">Closing prices, oldest first.</param>
    /// <returns>The maximum drawdown in percent, rounded to two decimals; zero when the series never declines.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="closes"/> is null.</exception>
    public static decimal MaximumDrawdownPercent(IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        if (closes.Count < 2)
        {
            return 0m;
        }

        var peak = closes[0];
        var drawdown = 0m;

        foreach (var close in closes)
        {
            peak = Math.Max(peak, close);
            if (peak <= 0m)
            {
                continue;
            }

            drawdown = Math.Max(drawdown, (peak - close) / peak * 100m);
        }

        return Round(drawdown);
    }
}
