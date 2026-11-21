using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// What measuring an event's price reaction produced (WI-0085): whether the reaction could be measured at all, the
/// abnormal return it found, the three score movements that follow from it, and the evidence the number rests on.
/// </summary>
/// <remarks>
/// A reaction that could not be measured reports <see cref="IsMeasured"/> false and zero movements — "we could not
/// measure it" is a different fact from "it measured zero", and the recalibration records the difference rather than
/// treating silence as an assessment. The fingerprint hashes the closes, the sessions and the result, never the clock
/// (DEC-039).
/// </remarks>
/// <param name="IsMeasured">Whether a reaction could be measured from the recorded sessions.</param>
/// <param name="AbnormalReturnPercent">
/// Return over the reaction window less the drift the baseline was already carrying, in percent; zero when nothing
/// could be measured.
/// </param>
/// <param name="ConfidenceImpact">Movement of the opportunity confidence score, in points (positive when the reaction was positive).</param>
/// <param name="RiskImpact">
/// Movement of the opportunity risk score, in points — the mirror of the confidence movement, because a reaction that
/// strengthens the thesis lowers risk and one that weakens it raises it.
/// </param>
/// <param name="ExpectationImpact">Movement of the recorded expectations, in points; the same sign as the confidence movement.</param>
/// <param name="BaselineSessions">Sessions the baseline was measured over, at most <see cref="EventReactionMeasurer.BaselineSessions"/>.</param>
/// <param name="ReactionSessions">Sessions the reaction was measured over, at most <see cref="EventReactionMeasurer.ReactionSessions"/>.</param>
/// <param name="Rationale">Why the reaction was measured, or why it could not be.</param>
/// <param name="EvidenceFingerprint">Digest of the closes and sessions the measurement read.</param>
/// <param name="Evidence">The closes and the arithmetic behind the result, one line each.</param>
public sealed record EventReactionMeasurement(
    bool IsMeasured,
    decimal AbnormalReturnPercent,
    decimal ConfidenceImpact,
    decimal RiskImpact,
    decimal ExpectationImpact,
    int BaselineSessions,
    int ReactionSessions,
    string Rationale,
    string EvidenceFingerprint,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Measures how the recorded price reacted to an event, so an ingested event can carry a measured movement instead of
/// a zero (WI-0085). The measurement is a pure function of the closes already in the system of record: the drift the
/// sessions before the event were carrying is subtracted from the move the sessions after it made, and the difference
/// is translated into points of the impact scale.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why a reaction and not an opinion.</b> A connector cannot measure what an event did to a score; the market can.
/// The window after the event is the only interval in which the event's effect is not entangled with everything else
/// that moved the price, and the baseline before it is the only control for the direction the stock was already
/// going. The result is arithmetic over recorded closes, reproducible from the same rows, and it never invents an
/// opinion about what the event <em>meant</em>.
/// </para>
/// <para>
/// <b>Scale.</b> <see cref="FullBandAbnormalReturnPercent"/> of abnormal return is one full material band
/// (<see cref="EventImpactCalculator.MaterialBandPoints"/> points), so an abnormal move is worth
/// <see cref="PointsPerPercent"/> points per percent and is capped at one band. The cap matters: a stock that halves
/// on a restatement is not five bands of event impact, it is an event whose effect the composite scores will already
/// reflect.
/// </para>
/// <para>
/// <b>What it deliberately does not do.</b> The baseline drift is the mean daily return of the sessions before the
/// event, not a fitted trend, and the reaction window is fixed at five sessions rather than chosen after inspecting
/// the prices: a window picked because it looks significant would be a result dressed as a measurement.
/// </para>
/// </remarks>
public static class EventReactionMeasurer
{
    /// <summary>Number of sessions the baseline is measured over, ending the session before the event.</summary>
    public const int BaselineSessions = 60;

    /// <summary>
    /// Fewest baseline sessions a measurement needs. Twenty sessions is roughly a month of trading: fewer than that
    /// and the drift estimate is noisy enough to be mistaken for the event's effect.
    /// </summary>
    public const int MinimumBaselineSessions = 20;

    /// <summary>Number of sessions the reaction is measured over, starting on the event date.</summary>
    public const int ReactionSessions = 5;

    /// <summary>Abnormal return, in percent, that is worth one full material band.</summary>
    public const decimal FullBandAbnormalReturnPercent = 12.5m;

    /// <summary>Most points one measurement can move a score: a full material band.</summary>
    public const decimal MaximumPoints = EventImpactCalculator.MaterialBandPoints;

    /// <summary>Points of the impact scale per percent of abnormal return.</summary>
    public const decimal PointsPerPercent = MaximumPoints / FullBandAbnormalReturnPercent;

    /// <summary>
    /// Measures the reaction an event's date divides its recorded sessions into.
    /// </summary>
    /// <param name="eventDate">
    /// Date the event occurred. Sessions before it form the baseline, sessions on or after it form the reaction
    /// window; a session falling on the event date belongs to the reaction, because the close of that day already
    /// contains what the market made of the news.
    /// </param>
    /// <param name="bars">Recorded sessions for the opportunity, in any order; sessions with no usable close are ignored.</param>
    /// <returns>The measurement, or an explanation of why none could be taken.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bars"/> is null.</exception>
    public static EventReactionMeasurement Measure(DateTime eventDate, IEnumerable<TradeBar> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);

        // Ordering happens here so a caller that streams newest-first, or joins two sources, cannot silently swap the
        // baseline and the window. A session with a non-positive close cannot be divided by and cannot be an entry or
        // an exit, so it is dropped rather than counted as a flat day.
        var usable = bars
            .Where(bar => bar is not null && bar.Close > 0m)
            .OrderBy(bar => bar.TradingDate)
            .ToArray();

        var baseline = usable
            .Where(bar => bar.TradingDate < eventDate)
            .TakeLast(BaselineSessions)
            .ToArray();

        var reaction = usable
            .Where(bar => bar.TradingDate >= eventDate)
            .Take(ReactionSessions)
            .ToArray();

        if (baseline.Length < MinimumBaselineSessions)
        {
            return NotMeasured(
                baseline.Length,
                reaction.Length,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"only {baseline.Length} session(s) are recorded before {eventDate:yyyy-MM-dd}, and {MinimumBaselineSessions} are required to estimate the drift the price was already carrying"));
        }

        if (reaction.Length == 0)
        {
            return NotMeasured(
                baseline.Length,
                reaction.Length,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"no session is recorded on or after {eventDate:yyyy-MM-dd}, so the market's reaction has not been observed yet"));
        }

        var entry = baseline[^1];
        var exit = reaction[^1];

        var rawReturn = Round((exit.Close - entry.Close) / entry.Close * 100m);
        var drift = Round(BaselineDailyDriftPercent(baseline) * reaction.Length);
        var abnormal = Round(rawReturn - drift);
        var points = Math.Clamp(Round(abnormal * PointsPerPercent), -MaximumPoints, MaximumPoints);

        return new EventReactionMeasurement(
            IsMeasured: true,
            AbnormalReturnPercent: abnormal,
            ConfidenceImpact: points,
            RiskImpact: -points,
            ExpectationImpact: points,
            BaselineSessions: baseline.Length,
            ReactionSessions: reaction.Length,
            Rationale: string.Create(
                CultureInfo.InvariantCulture,
                $"The recorded closes moved {Format(rawReturn)}% over the {reaction.Length} session(s) from {entry.TradingDate:yyyy-MM-dd} to {exit.TradingDate:yyyy-MM-dd} while the {baseline.Length}-session baseline was drifting {Format(drift)}%, so the abnormal move is {Format(abnormal)}% — {Format(points)} point(s) of the {Format(MaximumPoints)}-point material band, measured rather than recorded."),
            EvidenceFingerprint: Fingerprint(eventDate, baseline, reaction, rawReturn, drift, abnormal, points),
            Evidence:
            [
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"baseline: {baseline.Length} session(s) ending {entry.TradingDate:yyyy-MM-dd} at {Format(entry.Close)}"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"reaction: {reaction.Length} session(s) from {reaction[0].TradingDate:yyyy-MM-dd} to {exit.TradingDate:yyyy-MM-dd} at {Format(exit.Close)}"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"raw return {Format(rawReturn)}% less baseline drift {Format(drift)}% = abnormal {Format(abnormal)}%"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"impact: {Format(points)} point(s) per axis (confidence {Format(points)}, risk {Format(-points)}, expectation {Format(points)}), capped at one {Format(MaximumPoints)}-point band"),
            ]);
    }

    /// <summary>
    /// The mean daily return of the baseline sessions, in percent. The mean is used rather than a compounded total
    /// because it is the drift <em>per session</em> that has to be carried across the reaction window, and it must not
    /// depend on how many sessions the baseline happens to hold.
    /// </summary>
    private static decimal BaselineDailyDriftPercent(IReadOnlyList<TradeBar> baseline)
    {
        if (baseline.Count < 2)
        {
            return 0m;
        }

        var total = 0m;

        for (var index = 1; index < baseline.Count; index++)
        {
            total += (baseline[index].Close - baseline[index - 1].Close) / baseline[index - 1].Close * 100m;
        }

        return total / (baseline.Count - 1);
    }

    /// <summary>
    /// The answer for an event whose reaction cannot be measured. It still names what was found, so the recalibration
    /// that records it can say why it moved nothing.
    /// </summary>
    private static EventReactionMeasurement NotMeasured(int baselineSessions, int reactionSessions, string reason) =>
        new(
            IsMeasured: false,
            AbnormalReturnPercent: 0m,
            ConfidenceImpact: 0m,
            RiskImpact: 0m,
            ExpectationImpact: 0m,
            BaselineSessions: baselineSessions,
            ReactionSessions: reactionSessions,
            Rationale: string.Create(CultureInfo.InvariantCulture, $"The event's price reaction could not be measured: {reason}."),
            EvidenceFingerprint: Digest(string.Create(CultureInfo.InvariantCulture, $"not-measured|{baselineSessions}|{reactionSessions}|{reason}")),
            Evidence: []);

    private static string Fingerprint(
        DateTime eventDate,
        IReadOnlyList<TradeBar> baseline,
        IReadOnlyList<TradeBar> reaction,
        decimal rawReturn,
        decimal drift,
        decimal abnormal,
        decimal points)
    {
        var builder = new StringBuilder();

        builder.Append(CultureInfo.InvariantCulture, $"event|{eventDate:yyyy-MM-dd};");

        foreach (var bar in baseline)
        {
            builder.Append(CultureInfo.InvariantCulture, $"b|{bar.TradingDate:yyyy-MM-dd}|{bar.Close};");
        }

        foreach (var bar in reaction)
        {
            builder.Append(CultureInfo.InvariantCulture, $"r|{bar.TradingDate:yyyy-MM-dd}|{bar.Close};");
        }

        // The clock is deliberately absent: the same closes must hash the same tomorrow (DEC-039).
        builder.Append(CultureInfo.InvariantCulture, $"raw|{rawReturn}|drift|{drift}|abnormal|{abnormal}|points|{points}");

        return Digest(builder.ToString());
    }

    private static string Digest(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
