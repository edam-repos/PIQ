using System.Globalization;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One request a bulk history read will make (<c>WAVE-5.2</c>, <c>WI-0297</c>): the ticker, the calendar year and the window that
/// year maps to.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the request is for.</param>
/// <param name="Year">The calendar year the window covers.</param>
/// <param name="From">First day of the window, inclusive.</param>
/// <param name="To">Last day of the window, inclusive — today for the current year.</param>
public sealed record BulkHistoryWindow(
    Guid OpportunityId,
    string Symbol,
    int Year,
    DateOnly From,
    DateOnly To);

/// <summary>
/// The plan a bulk history read publishes before it spends anything (<c>WAVE-5.2</c>, <c>WI-0297</c>, <c>DEC-189</c>): every
/// ticker-year it will request, and the number of requests that is.
/// </summary>
/// <param name="Windows">The requests, ticker by ticker and year by year, oldest first.</param>
/// <param name="Tickers">How many tracked tickers the plan covers.</param>
/// <param name="Years">How many calendar years each ticker is read over.</param>
/// <param name="Requests">How many provider requests the run would make — one per window.</param>
public sealed record BulkHistoryPlan(
    IReadOnlyList<BulkHistoryWindow> Windows,
    int Tickers,
    int Years,
    int Requests)
{
    /// <summary>Whether the plan asks for nothing.</summary>
    public bool IsEmpty => Windows.Count == 0;
}

/// <summary>
/// Plans a bulk history read (<c>WAVE-5.2</c>, <c>WI-0297</c>): one request per ticker per calendar year, the current year ending
/// today, so the cost is known before a provider is called (<c>DEC-189</c> point 3, the fill plan's posture).
/// </summary>
/// <remarks>
/// <para>
/// <b>The plan is the unit of the budget.</b> A run that exceeds its ceiling is refused before the first request, naming the count
/// it would have made; a run that is admitted reports what it wrote window by window, so a partial read says what it skipped.
/// </para>
/// <para>
/// <b>Calendar years, not rolling windows.</b> The years are the provider's own natural key, so two runs over the same year
/// re-deliver the same facts and the ingestion path's fingerprint makes the replay harmless.
/// </para>
/// </remarks>
public static class BulkHistoryPlanner
{
    /// <summary>Default number of years a bulk read covers.</summary>
    public const int DefaultYears = 10;

    /// <summary>Most years a bulk read may cover in one plan.</summary>
    public const int MaximumYears = 15;

    /// <summary>Default ceiling on the requests one run may make.</summary>
    public const int DefaultMaximumRequests = 100;

    /// <summary>
    /// Plans the windows for the named tickers.
    /// </summary>
    /// <param name="tickers">The tracked tickers, in the order the read returned them.</param>
    /// <param name="years">Calendar years to cover, clamped to <see cref="DefaultYears"/> when not positive and to
    /// <see cref="MaximumYears"/> at the top.</param>
    /// <param name="today">The day the plan is made; the current year ends here.</param>
    /// <returns>The plan, with one window per ticker-year.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tickers"/> is null.</exception>
    public static BulkHistoryPlan Plan(
        IReadOnlyList<(Guid OpportunityId, string Symbol)> tickers,
        int years,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(tickers);

        var span = Clamp(years);
        var firstYear = today.Year - span + 1;
        var windows = new List<BulkHistoryWindow>(tickers.Count * span);

        foreach (var (opportunityId, symbol) in tickers)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                continue;
            }

            for (var year = firstYear; year <= today.Year; year++)
            {
                var from = new DateOnly(year, 1, 1);
                var to = year == today.Year ? today : new DateOnly(year, 12, 31);

                windows.Add(new(opportunityId, symbol, year, from, to));
            }
        }

        return new(windows, tickers.Count(ticker => !string.IsNullOrWhiteSpace(ticker.Symbol)), span, windows.Count);
    }

    /// <summary>What the plan says, in one sentence, so a reader sees the cost before the run.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The sentence.</returns>
    public static string Describe(BulkHistoryPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.IsEmpty)
        {
            return "No tracked ticker is recorded, so a bulk history read would make no request.";
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{plan.Requests} request(s): {plan.Tickers} tracked ticker(s) × {plan.Years} calendar year(s), one request per ticker-year, oldest first. The run reports what each window wrote, and a window that fails says why.");
    }

    private static int Clamp(int years) =>
        years <= 0 ? DefaultYears : Math.Min(years, MaximumYears);
}
