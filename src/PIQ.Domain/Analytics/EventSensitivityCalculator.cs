using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// How much a recorded event can move an opportunity's scores — the platform's <b>EventSensitivityScore</b>
/// (WI-0025).
/// </summary>
/// <param name="IsMeasurable">Whether any event or assumption was recorded to measure sensitivity from.</param>
/// <param name="Score">Event sensitivity 0–100; higher means an event moves more.</param>
/// <param name="Rationale">Explanation produced with the score.</param>
/// <param name="Evidence">The observations the score was derived from.</param>
public sealed record EventSensitivityResult(
    bool IsMeasurable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Computes <b>EventSensitivityScore</b> from what recorded events have already done to the opportunity and how
/// fragile its assumptions are (WI-0025). It is the input WI-0029's recalibration reads: an opportunity whose
/// recorded events have moved its scores by twenty-five points responds to the next event very differently from one
/// whose events have moved them by two.
/// </summary>
/// <remarks>
/// A material event is defined as a twenty-five point movement in one of its recorded impact fields — the same
/// <see cref="EventImpactCalculator.MaterialBandPoints"/> band WI-0029 scores significance against, so sensitivity
/// and significance are measured on one scale. An opportunity with no recorded event has zero recorded
/// sensitivity: nothing has moved it yet, which is a fact about the record, not a guess about the future.
/// </remarks>
public static class EventSensitivityCalculator
{
    /// <summary>Weight of how much recorded events have moved the scores.</summary>
    public const decimal RecordedImpactWeight = 0.50m;

    /// <summary>Weight of how many events were recorded in the trailing year.</summary>
    public const decimal EventDensityWeight = 0.30m;

    /// <summary>Weight of the share of assumptions that recorded evidence has not validated.</summary>
    public const decimal FragileAssumptionWeight = 0.20m;

    /// <summary>Events in the trailing year at which the density component scores 100.</summary>
    public const decimal BusyEventCount = 8m;

    /// <summary>Days the event density is measured over.</summary>
    public const int EventWindowDays = 365;

    /// <summary>Measures how sensitive the opportunity is to event impact.</summary>
    /// <param name="context">Recorded facts the measurement may read.</param>
    /// <returns>The event-sensitivity score with its components.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static EventSensitivityResult Measure(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var evidence = new List<string>();
        decimal? impactScore = null;
        if (context.Events.Count > 0)
        {
            var meanMagnitude = context.Events
                .Select(recorded => (Math.Abs(recorded.ConfidenceImpact)
                                     + Math.Abs(recorded.RiskImpact)
                                     + Math.Abs(recorded.ExpectationImpact)) / 3m)
                .Average();
            impactScore = MoifScoring.Scale(meanMagnitude, 0m, EventImpactCalculator.MaterialBandPoints);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} recorded event(s) moved the scores by {1} point(s) on average, impact sensitivity {2}",
                context.Events.Count,
                MoifScoring.Format(meanMagnitude),
                MoifScoring.Format(impactScore.Value)));
        }

        var windowStart = context.AsOf.AddDays(-EventWindowDays);
        var recentEvents = context.Events.Count(recorded => recorded.EventDate >= windowStart);
        var densityScore = MoifScoring.Scale(recentEvents, 0m, BusyEventCount);
        evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} event(s) in the trailing {1} day(s), density sensitivity {2}",
            recentEvents,
            EventWindowDays,
            MoifScoring.Format(densityScore)));

        var assumptions = context.Thesis?.Assumptions.ToArray() ?? [];
        decimal? fragileScore = null;
        if (assumptions.Length > 0)
        {
            var unvalidated = assumptions.Count(assumption =>
                !string.Equals(assumption.ValidationStatus, AssumptionValidationStatus.Validated, StringComparison.Ordinal));
            fragileScore = MoifScoring.Scale((decimal)unvalidated / assumptions.Length * 100m, 0m, 100m);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} of {1} assumption(s) are not validated, fragility sensitivity {2}",
                unvalidated,
                assumptions.Length,
                MoifScoring.Format(fragileScore.Value)));
        }

        var score = MoifScoring.WeightedMean(
            (RecordedImpactWeight, impactScore),
            (EventDensityWeight, densityScore),
            (FragileAssumptionWeight, fragileScore));

        var measurable = context.Events.Count > 0 || assumptions.Length > 0;
        if (score is null || !measurable)
        {
            return new EventSensitivityResult(
                IsMeasurable: false,
                Score: 0m,
                "No event and no assumption is recorded, so nothing about this opportunity has shown itself to be event sensitive; the score reads zero.",
                evidence);
        }

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Event sensitivity {MoifScoring.Format(score.Value)}: recorded impact {MoifScoring.Format(impactScore)}, event density {MoifScoring.Format(densityScore)} and assumption fragility {MoifScoring.Format(fragileScore)}.");

        return new EventSensitivityResult(IsMeasurable: true, MoifScoring.Round(score.Value), rationale, evidence);
    }
}
