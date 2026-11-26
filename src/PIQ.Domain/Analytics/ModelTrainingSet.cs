using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One recorded row a statistical model may be fitted on (<c>WI-0140</c>, <c>DEC-113</c>): a window of recorded sessions,
/// the three facts measured from it, and the forward risk the record shows after it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Every field is read from a recorded session.</b> A feature is measured over sessions whose closes are already
/// stored; the target is measured over sessions the record already contains after the window. The row is therefore a
/// fact about the past, never an estimate of the future, until a model trained on many such rows is asked to say
/// something about a window whose outcome is not recorded yet — and even then it is an estimate with an error
/// (<c>DEC-111</c>).
/// </para>
/// <para>
/// <b>The forward window does not overlap the feature window.</b> <see cref="TargetStart"/> is the session after
/// <see cref="WindowEnd"/> and <see cref="TargetEnd"/> is <see cref="HorizonSessions"/> sessions later, so a row cannot
/// be right by construction.
/// </para>
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity the bars belong to.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="WindowStart">First reserved session of the feature window.</param>
/// <param name="WindowEnd">Last reserved session of the feature window, the row's "as of" date.</param>
/// <param name="TargetStart">First forward session, whose close is the first outcome the row is measured against.</param>
/// <param name="TargetEnd">Last forward session.</param>
/// <param name="TrailingVolatilityPercent">Annualised standard deviation of the window's daily returns, percent.</param>
/// <param name="TrailingDrawdownPercent">Largest peak-to-trough decline inside the window, percent.</param>
/// <param name="TrailingMomentumPercent">Window's recorded price change, percent.</param>
/// <param name="ForwardVolatilityPercent">Annualised standard deviation of the forward sessions' daily returns, percent.</param>
public sealed record ModelObservation(
    Guid OpportunityId,
    string Symbol,
    DateTime WindowStart,
    DateTime WindowEnd,
    DateTime TargetStart,
    DateTime TargetEnd,
    decimal TrailingVolatilityPercent,
    decimal TrailingDrawdownPercent,
    decimal TrailingMomentumPercent,
    decimal ForwardVolatilityPercent)
{
    /// <summary>The three features in a fixed order, the order the fitted coefficients are reported in.</summary>
    public IReadOnlyList<decimal> Features =>
        [TrailingVolatilityPercent, TrailingDrawdownPercent, TrailingMomentumPercent];
}

/// <summary>
/// What the platform actually holds to fit on (<c>WI-0140</c>, <c>DEC-113</c>): the members, the windows the recorded
/// sessions support, the calendar the rows span and the members that could not contribute a single row.
/// </summary>
/// <remarks>
/// This is the answer to "train it on history" stated as a measurement. A cohort of ten opportunities that each hold
/// forty recorded sessions supports rows over a short calendar window and nothing longer; the coverage says so and the
/// fit is refused rather than fitted on a sample too small to carry the claim (<c>DEC-104</c>).
/// </remarks>
/// <param name="Members">Members the caller named, after resolution.</param>
/// <param name="MembersWithWindows">Members whose recorded sessions support at least one window.</param>
/// <param name="Observations">Rows the recorded sessions support in total.</param>
/// <param name="FirstWindowStart">Oldest feature window reserved, or <c>null</c> when no row exists.</param>
/// <param name="LastWindowEnd">Newest feature window reserved, or <c>null</c> when no row exists.</param>
/// <param name="WindowSessions">Sessions each feature window spans.</param>
/// <param name="HorizonSessions">Sessions each forward window spans.</param>
/// <param name="Absences">One line per member the record could not give a row, naming what was missing.</param>
public sealed record TrainingSetCoverage(
    int Members,
    int MembersWithWindows,
    int Observations,
    DateTime? FirstWindowStart,
    DateTime? LastWindowEnd,
    int WindowSessions,
    int HorizonSessions,
    IReadOnlyList<string> Absences);

/// <summary>The recorded rows and the coverage they came from (<c>WI-0140</c>).</summary>
/// <param name="Observations">The rows, ordered oldest first by the date their forward window opens.</param>
/// <param name="Coverage">What the platform held and what it could not use.</param>
public sealed record ModelTrainingSet(
    IReadOnlyList<ModelObservation> Observations,
    TrainingSetCoverage Coverage);

/// <summary>
/// The window a model is asked about: the most recent reserved sessions of one member, whose forward outcome the record
/// does not contain yet (<c>WI-0142</c>).
/// </summary>
/// <remarks>
/// This is the only place a model output can be about the present rather than the past, and it is deliberately a
/// <em>feature</em> window with no target: the served number is the model's estimate of the risk the next horizon holds,
/// with the hold-out error beside it, and never a record of what happened (<c>DEC-111</c>).
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity the bars belong to.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="WindowStart">First session of the window.</param>
/// <param name="WindowEnd">Last recorded session of the window, the row's "as of" date.</param>
/// <param name="Features">The three measured features, in the model's order.</param>
public sealed record RecordedFeatureWindow(
    Guid OpportunityId,
    string Symbol,
    DateTime WindowStart,
    DateTime WindowEnd,
    IReadOnlyList<decimal> Features);

/// <summary>
/// Turns recorded bar series into the rows a model may be fitted on (<c>WI-0140</c>, <c>DEC-113</c>), as one pure
/// function over rows the platform already stored.
/// </summary>
/// <remarks>
/// The builder reserves a feature window and a forward window out of the same recorded series, and measures the three
/// features with the arithmetic the MOIF dimensions already use (<see cref="MoifScoring.AnnualisedVolatility"/>,
/// <see cref="MoifScoring.MaximumDrawdownPercent"/>), so a risk estimate and a risk sub-score are on one scale rather than
/// two. It never invents a session, never fills a missing close and never wraps around the end of the series: a member
/// whose record is too short contributes an absence, not a row.
/// </remarks>
public static class ModelTrainingSetBuilder
{
    /// <summary>Sessions a feature window spans unless the caller asks for another number.</summary>
    public const int DefaultWindowSessions = 20;

    /// <summary>Sessions a forward window spans unless the caller asks for another number.</summary>
    public const int DefaultHorizonSessions = 10;

    /// <summary>Shortest feature window the builder accepts; fewer sessions has no dispersion to measure.</summary>
    public const int MinimumWindowSessions = 5;

    /// <summary>Shortest forward window the builder accepts; one session cannot carry a risk measure.</summary>
    public const int MinimumHorizonSessions = 2;

    /// <summary>Longest feature window the builder accepts; a longer one is not a window, it is the history.</summary>
    public const int MaximumWindowSessions = 120;

    /// <summary>Longest forward window the builder accepts.</summary>
    public const int MaximumHorizonSessions = 60;

    /// <summary>Validates a window and horizon pair, stating why it was refused.</summary>
    /// <param name="windowSessions">Sessions in the feature window.</param>
    /// <param name="horizonSessions">Sessions in the forward window.</param>
    /// <returns>The reason the pair cannot be used, or <c>null</c> when it can.</returns>
    public static string? Validate(int windowSessions, int horizonSessions)
    {
        if (windowSessions < MinimumWindowSessions || windowSessions > MaximumWindowSessions)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The feature window must span {MinimumWindowSessions} to {MaximumWindowSessions} recorded sessions; {windowSessions} was asked for.");
        }

        if (horizonSessions < MinimumHorizonSessions || horizonSessions > MaximumHorizonSessions)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The forward window must span {MinimumHorizonSessions} to {MaximumHorizonSessions} recorded sessions; {horizonSessions} was asked for.");
        }

        return null;
    }

    /// <summary>Builds the rows a cohort's recorded sessions support.</summary>
    /// <param name="series">Recorded bar series of the cohort's members, in any order.</param>
    /// <param name="windowSessions">Sessions each feature window spans.</param>
    /// <param name="horizonSessions">Sessions each forward window spans.</param>
    /// <returns>The rows, oldest first, and the coverage they came from.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The window or horizon is outside the documented band.</exception>
    public static ModelTrainingSet Build(
        IEnumerable<RecordedBarSeries> series,
        int windowSessions,
        int horizonSessions)
    {
        ArgumentNullException.ThrowIfNull(series);

        if (Validate(windowSessions, horizonSessions) is { } reason)
        {
            throw new ArgumentOutOfRangeException(nameof(windowSessions), reason);
        }

        var members = series.Where(recorded => recorded is not null).ToArray();
        var observations = new List<ModelObservation>();
        var absences = new List<string>();
        var withWindows = 0;

        foreach (var member in members)
        {
            var bars = member.Bars
                .Where(bar => bar is not null)
                .OrderBy(bar => bar.TradingDate)
                .ToArray();

            var required = windowSessions + horizonSessions;
            if (bars.Length < required + 1)
            {
                absences.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{member.Symbol} holds {bars.Length} recorded session(s); a {windowSessions}-session window with a {horizonSessions}-session outcome needs {required + 1}, so this member contributes no row."));
                continue;
            }

            var contributed = 0;

            // The last start index that leaves a whole forward window recorded after the feature window.
            var lastStart = bars.Length - required - 1;

            for (var start = 0; start <= lastStart; start++)
            {
                var window = bars[start..(start + windowSessions)];

                // The forward slice keeps the window's last close as the base the first forward return is measured from,
                // so it carries one more close than the horizon and exactly `horizon` returns.
                var forward = bars[(start + windowSessions - 1)..(start + required)];

                var observation = Observe(member, window, forward);
                if (observation is null)
                {
                    continue;
                }

                observations.Add(observation);
                contributed++;
            }

            if (contributed > 0)
            {
                withWindows++;
            }
            else
            {
                absences.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{member.Symbol} holds {bars.Length} recorded session(s) and none of them carries a usable close series, so this member contributes no row."));
            }
        }

        var ordered = observations
            .OrderBy(observation => observation.TargetStart)
            .ThenBy(observation => observation.OpportunityId)
            .ThenBy(observation => observation.TargetEnd)
            .ToArray();

        var coverage = new TrainingSetCoverage(
            Members: members.Length,
            MembersWithWindows: withWindows,
            Observations: ordered.Length,
            FirstWindowStart: ordered.Length == 0 ? null : ordered.Min(observation => observation.WindowStart),
            LastWindowEnd: ordered.Length == 0 ? null : ordered.Max(observation => observation.WindowEnd),
            WindowSessions: windowSessions,
            HorizonSessions: horizonSessions,
            Absences: absences);

        return new ModelTrainingSet(ordered, coverage);
    }

    /// <summary>
    /// Projects the most recent reserved window of one member, the window a served estimate is about (<c>WI-0142</c>).
    /// </summary>
    /// <param name="series">Recorded series of the member.</param>
    /// <param name="windowSessions">Sessions the window spans.</param>
    /// <returns>The window's features, or <c>null</c> when the member's record is shorter than the window or holds a non-positive close.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The window is outside the documented band.</exception>
    public static RecordedFeatureWindow? Project(RecordedBarSeries series, int windowSessions)
    {
        ArgumentNullException.ThrowIfNull(series);

        if (windowSessions < MinimumWindowSessions || windowSessions > MaximumWindowSessions)
        {
            throw new ArgumentOutOfRangeException(
                nameof(windowSessions),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The feature window must span {MinimumWindowSessions} to {MaximumWindowSessions} recorded sessions; {windowSessions} was asked for."));
        }

        var bars = series.Bars
            .Where(bar => bar is not null)
            .OrderBy(bar => bar.TradingDate)
            .ToArray();

        if (bars.Length < windowSessions || bars.Any(bar => bar.Close <= 0m))
        {
            return null;
        }

        var window = bars[^windowSessions..];
        var closes = window.Select(bar => bar.Close).ToArray();

        return new RecordedFeatureWindow(
            series.OpportunityId,
            series.Symbol,
            window[0].TradingDate,
            window[^1].TradingDate,
            [
                MoifScoring.AnnualisedVolatility(closes),
                MoifScoring.MaximumDrawdownPercent(closes),
                Math.Round((closes[^1] / closes[0] - 1m) * 100m, 2, MidpointRounding.AwayFromZero),
            ]);
    }

    private static ModelObservation? Observe(
        RecordedBarSeries member,
        IReadOnlyList<TradeBar> window,
        IReadOnlyList<TradeBar> forward)
    {
        if (window.Any(bar => bar.Close <= 0m) || forward.Any(bar => bar.Close <= 0m))
        {
            // A non-positive close is not a price: the row is skipped rather than repaired.
            return null;
        }

        var closes = window.Select(bar => bar.Close).ToArray();
        var forwardCloses = forward.Select(bar => bar.Close).ToArray();

        var momentum = Math.Round((closes[^1] / closes[0] - 1m) * 100m, 2, MidpointRounding.AwayFromZero);

        return new ModelObservation(
            member.OpportunityId,
            member.Symbol,
            window[0].TradingDate,
            window[^1].TradingDate,
            forward[1].TradingDate,
            forward[^1].TradingDate,
            MoifScoring.AnnualisedVolatility(closes),
            MoifScoring.MaximumDrawdownPercent(closes),
            momentum,
            MoifScoring.AnnualisedVolatility(forwardCloses));
    }
}
