using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One earlier window of the same recorded series that resembles the window the caller asked about (<c>WI-0143</c>,
/// <c>DEC-114</c>), described by what the record shows happened after it.
/// </summary>
/// <remarks>
/// Similarity is measured on the shape of the path — both windows are re-based to their first close and compared point by
/// point — so a $12 stock and a $400 stock can be compared without the comparison being about their price level. The
/// forward return and volatility are <em>recorded</em> facts about that window's aftermath, not a statement about the
/// window the caller asked about.
/// </remarks>
/// <param name="WindowStart">First session of the earlier window.</param>
/// <param name="WindowEnd">Last session of the earlier window.</param>
/// <param name="PathDistance">Root-mean-square difference of the two re-based paths, in percentage points.</param>
/// <param name="OutcomeEnd">Last forward session the record holds after that window.</param>
/// <param name="ForwardReturnPercent">Recorded price move over the forward sessions, percent.</param>
/// <param name="ForwardVolatilityPercent">Recorded annualised volatility over the forward sessions, percent.</param>
public sealed record RecordedAnalogue(
    DateTime WindowStart,
    DateTime WindowEnd,
    decimal PathDistance,
    DateTime OutcomeEnd,
    decimal ForwardReturnPercent,
    decimal ForwardVolatilityPercent);

/// <summary>
/// What searching the record for similar windows produced (<c>WI-0143</c>, <c>DEC-114</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>It is not a forecast.</b> The platform reports which earlier windows resembled the asked-about window and what the
/// record shows happened after them, with the sample size and the spread. A reader is free to find the cluster
/// suggestive; the platform does not conclude a direction from it, and no field here is a target or a recommendation
/// (<c>DEC-111</c>).
/// </para>
/// <para>
/// <b>Analogues cannot overlap the window they are compared to.</b> The series holds windows at every session, so
/// "similar" would be trivially satisfied by the window's own neighbours; a candidate must end before the asked-about
/// window begins and must have a complete recorded outcome after it.
/// </para>
/// </remarks>
/// <param name="IsAssessable">Whether the record held enough earlier windows to compare.</param>
/// <param name="Reason">Why no comparison was possible, or <c>null</c> when one was.</param>
/// <param name="WindowStart">First session of the window the caller asked about.</param>
/// <param name="WindowEnd">Last recorded session of that window.</param>
/// <param name="WindowSessions">Sessions each window spans.</param>
/// <param name="HorizonSessions">Sessions each recorded outcome spans.</param>
/// <param name="Candidates">Earlier windows the series supported as candidates.</param>
/// <param name="NeighboursRequested">How many neighbours the caller asked for.</param>
/// <param name="Analogues">The nearest candidates, closest first.</param>
/// <param name="MedianForwardReturnPercent">Median recorded forward move over the analogues; <c>null</c> when none was found.</param>
/// <param name="MeanForwardVolatilityPercent">Mean recorded forward volatility over the analogues; <c>null</c> when none was found.</param>
/// <param name="Note">A sentence naming what the result is and is not.</param>
/// <param name="EvidenceFingerprint">Digest of the asked-about window, the analogues and their outcomes.</param>
public sealed record AnalogueDiscoveryResult(
    bool IsAssessable,
    string? Reason,
    DateTime? WindowStart,
    DateTime? WindowEnd,
    int WindowSessions,
    int HorizonSessions,
    int Candidates,
    int NeighboursRequested,
    IReadOnlyList<RecordedAnalogue> Analogues,
    decimal? MedianForwardReturnPercent,
    decimal? MeanForwardVolatilityPercent,
    string Note,
    string EvidenceFingerprint);

/// <summary>
/// Finds the recorded windows most like a given one and reports what the record shows happened after them
/// (<c>WI-0143</c>, <c>DEC-114</c>).
/// </summary>
public static class AnalogueDiscovery
{
    /// <summary>Neighbours reported unless the caller asks for another number.</summary>
    public const int DefaultNeighbours = 5;

    /// <summary>Most neighbours a caller may ask for.</summary>
    public const int MaximumNeighbours = 10;

    /// <summary>Fewest candidates a comparison needs before it is reported.</summary>
    public const int MinimumCandidates = 3;

    /// <summary>Searches the series for windows resembling its most recent one.</summary>
    /// <param name="series">Recorded series of the member the question is about.</param>
    /// <param name="windowSessions">Sessions each window spans.</param>
    /// <param name="horizonSessions">Sessions each recorded outcome spans.</param>
    /// <param name="neighbours">How many neighbours to report.</param>
    /// <returns>The neighbours and their recorded outcomes, or the reason there are none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is null.</exception>
    public static AnalogueDiscoveryResult Discover(
        RecordedBarSeries series,
        int windowSessions,
        int horizonSessions,
        int neighbours = DefaultNeighbours)
    {
        ArgumentNullException.ThrowIfNull(series);

        if (ModelTrainingSetBuilder.Validate(windowSessions, horizonSessions) is { } invalid)
        {
            throw new ArgumentOutOfRangeException(nameof(windowSessions), invalid);
        }

        var requested = Math.Clamp(neighbours, 1, MaximumNeighbours);

        var bars = series.Bars
            .Where(bar => bar is not null)
            .OrderBy(bar => bar.TradingDate)
            .ToArray();

        if (bars.Length < (2 * windowSessions) + horizonSessions + MinimumCandidates - 1 || bars.Any(bar => bar.Close <= 0m))
        {
            return NotAssessable(
                series,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{series.Symbol} holds {bars.Length} recorded session(s); comparing a {windowSessions}-session window with earlier windows that have a {horizonSessions}-session outcome needs at least {(2 * windowSessions) + horizonSessions + MinimumCandidates - 1}."),
                windowSessions,
                horizonSessions,
                requested,
                0);
        }

        var target = bars[^windowSessions..];
        var targetPath = Rebase(target);

        // A candidate must end before the asked-about window starts and must have its whole forward outcome recorded, so
        // the comparison can never borrow the window it is being compared to.
        var lastCandidateStart = bars.Length - (2 * windowSessions) - horizonSessions;

        var candidates = new List<(int Start, decimal Distance)>();

        for (var start = 0; start <= lastCandidateStart; start++)
        {
            var candidate = bars[start..(start + windowSessions)];
            candidates.Add((start, Distance(targetPath, Rebase(candidate))));
        }

        if (candidates.Count < MinimumCandidates)
        {
            return NotAssessable(
                series,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{series.Symbol} holds {candidates.Count} earlier window(s) with a recorded outcome; a comparison needs at least {MinimumCandidates}."),
                windowSessions,
                horizonSessions,
                requested,
                candidates.Count);
        }

        var analogues = candidates
            .OrderBy(candidate => candidate.Distance)
            .ThenBy(candidate => candidate.Start)
            .Take(requested)
            .Select(candidate => Describe(bars, candidate.Start, windowSessions, horizonSessions, candidate.Distance))
            .ToArray();

        var returns = analogues.Select(analogue => analogue.ForwardReturnPercent).ToArray();

        return new AnalogueDiscoveryResult(
            IsAssessable: true,
            Reason: null,
            WindowStart: target[0].TradingDate,
            WindowEnd: target[^1].TradingDate,
            WindowSessions: windowSessions,
            HorizonSessions: horizonSessions,
            Candidates: candidates.Count,
            NeighboursRequested: requested,
            Analogues: analogues,
            MedianForwardReturnPercent: Median(returns),
            MeanForwardVolatilityPercent: Math.Round(analogues.Average(analogue => analogue.ForwardVolatilityPercent), 4, MidpointRounding.AwayFromZero),
            Note: string.Create(
                CultureInfo.InvariantCulture,
                $"The {analogues.Length} earlier window(s) whose recorded path most resembles the window ending {target[^1].TradingDate:yyyy-MM-dd}, out of {candidates.Count} the record holds. Each is described by what the record shows happened in the {horizonSessions} session(s) after it. This is a description of the record, not a forecast: the platform does not conclude a direction from it."),
            EvidenceFingerprint: Fingerprint(series, target, analogues));
    }

    private static RecordedAnalogue Describe(
        TradeBar[] bars,
        int start,
        int windowSessions,
        int horizonSessions,
        decimal distance)
    {
        var window = bars[start..(start + windowSessions)];
        var forward = bars[(start + windowSessions - 1)..(start + windowSessions + horizonSessions)];

        var forwardReturn = Math.Round(
            (forward[^1].Close / forward[0].Close - 1m) * 100m,
            4,
            MidpointRounding.AwayFromZero);

        return new RecordedAnalogue(
            window[0].TradingDate,
            window[^1].TradingDate,
            Math.Round(distance, 4, MidpointRounding.AwayFromZero),
            forward[^1].TradingDate,
            forwardReturn,
            MoifScoring.AnnualisedVolatility(forward.Select(bar => bar.Close).ToArray()));
    }

    private static decimal[] Rebase(IReadOnlyList<TradeBar> window)
    {
        var first = window[0].Close;
        var path = new decimal[window.Count];

        for (var index = 0; index < window.Count; index++)
        {
            path[index] = (window[index].Close / first - 1m) * 100m;
        }

        return path;
    }

    private static decimal Distance(IReadOnlyList<decimal> compared, IReadOnlyList<decimal> candidate)
    {
        var sum = 0d;

        for (var index = 0; index < compared.Count; index++)
        {
            var difference = (double)(compared[index] - candidate[index]);
            sum += difference * difference;
        }

        return (decimal)Math.Sqrt(sum / compared.Count);
    }

    private static decimal? Median(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            return null;
        }

        var ordered = values.OrderBy(value => value).ToArray();
        var middle = ordered.Length / 2;

        return ordered.Length % 2 == 1
            ? ordered[middle]
            : Math.Round((ordered[middle - 1] + ordered[middle]) / 2m, 4, MidpointRounding.AwayFromZero);
    }

    private static AnalogueDiscoveryResult NotAssessable(
        RecordedBarSeries series,
        string reason,
        int windowSessions,
        int horizonSessions,
        int requested,
        int candidates) =>
        new(
            IsAssessable: false,
            Reason: reason,
            WindowStart: null,
            WindowEnd: null,
            WindowSessions: windowSessions,
            HorizonSessions: horizonSessions,
            Candidates: candidates,
            NeighboursRequested: requested,
            Analogues: [],
            MedianForwardReturnPercent: null,
            MeanForwardVolatilityPercent: null,
            Note: "No analogue is reported: there is nothing in the record to compare this window with yet.",
            EvidenceFingerprint: Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(
                CultureInfo.InvariantCulture,
                $"not-assessable|{series.OpportunityId:N}|{series.Bars.Count}|{windowSessions}|{horizonSessions}|{reason}")))));

    private static string Fingerprint(
        RecordedBarSeries series,
        IReadOnlyList<TradeBar> target,
        IReadOnlyList<RecordedAnalogue> analogues)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"target|{series.OpportunityId:N}|");

        foreach (var bar in target)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{bar.TradingDate:yyyy-MM-dd}|{bar.Close:0.####};");
        }

        foreach (var analogue in analogues)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"analogue|{analogue.WindowStart:yyyy-MM-dd}|{analogue.WindowEnd:yyyy-MM-dd}|{analogue.PathDistance:0.####}|{analogue.ForwardReturnPercent:0.####}|{analogue.ForwardVolatilityPercent:0.####}|");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
