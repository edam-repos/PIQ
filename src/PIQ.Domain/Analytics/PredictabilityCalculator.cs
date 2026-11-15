using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// How stable the opportunity's operating environment is — the platform's <b>Predictability</b> score (WI-0025,
/// WI-0026).
/// </summary>
/// <param name="IsMeasurable">Whether any stability could be measured from recorded facts.</param>
/// <param name="Score">Environment stability 0–100; higher is more predictable.</param>
/// <param name="Rationale">Explanation produced with the score.</param>
/// <param name="Evidence">The observations the score was derived from.</param>
public sealed record EnvironmentStabilityResult(
    bool IsMeasurable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Computes <b>Predictability</b> as environment stability: how calm the recorded conditions are, independently of
/// how much evidence exists (WI-0026). A heavily researched company in a violently unstable environment is
/// high-confidence and low-predictability; a barely researched one in a quiet environment is the reverse. That is
/// exactly why the platform refuses to collapse the two.
/// </summary>
/// <remarks>
/// Every component measures dispersion over time: annualised price volatility, the dispersion of reported gross
/// margin, the dispersion of year-over-year revenue growth, and how many events the trailing year recorded. None of
/// them counts records — counting evidence is <see cref="EvidenceDepthCalculator"/>'s job.
/// </remarks>
public static class PredictabilityCalculator
{
    /// <summary>Weight of annualised price volatility.</summary>
    public const decimal VolatilityWeight = 0.35m;

    /// <summary>Weight of reported-margin dispersion.</summary>
    public const decimal MarginStabilityWeight = 0.25m;

    /// <summary>Weight of growth dispersion.</summary>
    public const decimal GrowthStabilityWeight = 0.20m;

    /// <summary>Weight of the event quietness.</summary>
    public const decimal EventQuietWeight = 0.20m;

    /// <summary>Annualised volatility, in percent, at which the volatility component scores 0.</summary>
    public const decimal VolatileEnvironmentPercent = 60m;

    /// <summary>Dispersion of gross margin, in percentage points, at which the margin component scores 0.</summary>
    public const decimal UnstableMarginPoints = 10m;

    /// <summary>Dispersion of revenue growth, in percentage points, at which the growth component scores 0.</summary>
    public const decimal UnstableGrowthPoints = 25m;

    /// <summary>Events in the trailing year at which the quietness component scores 0.</summary>
    public const decimal BusyEventCount = 12m;

    /// <summary>Days the event density is measured over.</summary>
    public const int EventWindowDays = 365;

    /// <summary>Measures the stability of the recorded environment.</summary>
    /// <param name="context">Recorded facts the measurement may read.</param>
    /// <returns>The environment-stability score with its components.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static EnvironmentStabilityResult Measure(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var evidence = new List<string>();
        var closes = context.OrderedBars.Select(bar => bar.Close).ToArray();
        var periods = context.OrderedFinancials;

        decimal? volatilityScore = null;
        if (closes.Length >= 3 && closes.All(close => close > 0m))
        {
            var volatility = MoifScoring.AnnualisedVolatility(closes);
            volatilityScore = MoifScoring.Scale(VolatileEnvironmentPercent - volatility, 0m, VolatileEnvironmentPercent);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "annualised price volatility {0}% over {1} bar(s), stability {2}",
                MoifScoring.Format(volatility),
                closes.Length,
                MoifScoring.Format(volatilityScore.Value)));
        }

        decimal? marginScore = null;
        var margins = periods.Select(period => period.GrossMarginPercent).ToArray();
        if (margins.Length >= 2)
        {
            var dispersion = MoifScoring.StandardDeviation(margins);
            marginScore = MoifScoring.Scale(UnstableMarginPoints - dispersion, 0m, UnstableMarginPoints);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "gross margin dispersion {0} point(s) over {1} period(s), stability {2}",
                MoifScoring.Format(dispersion),
                margins.Length,
                MoifScoring.Format(marginScore.Value)));
        }

        decimal? growthScore = null;
        var growths = FinancialGrowthCalculator.Compute(periods)
            .Where(growth => growth.RevenueGrowthPercent is not null)
            .Select(growth => growth.RevenueGrowthPercent!.Value)
            .ToArray();
        if (growths.Length >= 2)
        {
            var dispersion = MoifScoring.StandardDeviation(growths);
            growthScore = MoifScoring.Scale(UnstableGrowthPoints - dispersion, 0m, UnstableGrowthPoints);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "revenue growth dispersion {0} point(s) over {1} comparable period(s), stability {2}",
                MoifScoring.Format(dispersion),
                growths.Length,
                MoifScoring.Format(growthScore.Value)));
        }

        var windowStart = context.AsOf.AddDays(-EventWindowDays);
        var recentEvents = context.Events.Count(recorded => recorded.EventDate >= windowStart);
        var eventScore = MoifScoring.Scale(BusyEventCount - recentEvents, 0m, BusyEventCount);
        evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} event(s) in the trailing {1} day(s), quietness {2}",
            recentEvents,
            EventWindowDays,
            MoifScoring.Format(eventScore)));

        // The event component is always computable, so on its own it would score an empty opportunity 100 — "nothing
        // recorded" would read as "perfectly stable". Stability needs at least one observation of something.
        var observed = volatilityScore is not null || marginScore is not null || growthScore is not null
                       || context.Events.Count > 0;

        var score = observed
            ? MoifScoring.WeightedMean(
                (VolatilityWeight, volatilityScore),
                (MarginStabilityWeight, marginScore),
                (GrowthStabilityWeight, growthScore),
                (EventQuietWeight, eventScore))
            : null;

        if (score is null)
        {
            return new EnvironmentStabilityResult(
                IsMeasurable: false,
                Score: 0m,
                "No price series, financial history or event is recorded, so the stability of the environment cannot be measured.",
                evidence);
        }

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Environment stability {MoifScoring.Format(score.Value)}: volatility component {MoifScoring.Format(volatilityScore)}, margin dispersion {MoifScoring.Format(marginScore)}, growth dispersion {MoifScoring.Format(growthScore)} and event quietness {MoifScoring.Format(eventScore)}.");

        return new EnvironmentStabilityResult(IsMeasurable: true, MoifScoring.Round(score.Value), rationale, evidence);
    }
}
