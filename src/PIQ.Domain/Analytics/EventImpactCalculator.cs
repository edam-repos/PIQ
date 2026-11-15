using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The five-level impact scale of PIQ 02 (Event Impact Classification). The values are deliberately the same as
/// <see cref="PIQ.Domain.Models.CatalystImpact"/>: PIQ defines one impact scale, so these constants are aliases of
/// that definition and can never drift from it. A second copy of the words would be a second truth, and the two
/// would disagree the first time one of them was edited (AGENTS.md §2, single source of truth).
/// </summary>
public static class EventImpactClassification
{
    /// <summary>Meaningfully strengthens the thesis, aliased from <see cref="CatalystImpact.StrongPositive"/>.</summary>
    public const string StrongPositive = PIQ.Domain.Models.CatalystImpact.StrongPositive;

    /// <summary>Supports the thesis, aliased from <see cref="CatalystImpact.Positive"/>.</summary>
    public const string Positive = PIQ.Domain.Models.CatalystImpact.Positive;

    /// <summary>Neither supports nor undermines the thesis, aliased from <see cref="CatalystImpact.Neutral"/>.</summary>
    public const string Neutral = PIQ.Domain.Models.CatalystImpact.Neutral;

    /// <summary>Works against the thesis, aliased from <see cref="CatalystImpact.Negative"/>.</summary>
    public const string Negative = PIQ.Domain.Models.CatalystImpact.Negative;

    /// <summary>Materially undermines the thesis, aliased from <see cref="CatalystImpact.StrongNegative"/>.</summary>
    public const string StrongNegative = PIQ.Domain.Models.CatalystImpact.StrongNegative;

    /// <summary>Every value the platform accepts, in the scale's own order (strong positive through strong negative).</summary>
    public static IReadOnlyList<string> All { get; } =
        [StrongPositive, Positive, Neutral, Negative, StrongNegative];

    /// <summary>
    /// Answers whether a recorded value is one of the five levels. An unknown value is not coerced to
    /// <see cref="Neutral"/>: an unrecognised classification is a fact about the record, and the calculator derives a
    /// classification from the recorded movement instead of silently trusting a value the platform cannot read.
    /// </summary>
    /// <param name="value">Candidate value, as recorded.</param>
    /// <returns><c>true</c> when the value is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);

    /// <summary>
    /// Answers whether a value is on the negative half of the scale (<see cref="Negative"/> or
    /// <see cref="StrongNegative"/>). Negative events are the ones that raise risk, cut confidence and can demand a
    /// notification, so the pair is asked as one question rather than spelled out at each call site.
    /// </summary>
    /// <param name="value">Candidate value, as recorded.</param>
    /// <returns><c>true</c> for <see cref="Negative"/> or <see cref="StrongNegative"/>.</returns>
    public static bool IsNegative(string? value) =>
        string.Equals(value, Negative, StringComparison.Ordinal)
        || string.Equals(value, StrongNegative, StringComparison.Ordinal);

    /// <summary>
    /// Answers whether a value is on the positive half of the scale (<see cref="Positive"/> or
    /// <see cref="StrongPositive"/>). <see cref="Neutral"/> is neither positive nor negative; it is its own fact.
    /// </summary>
    /// <param name="value">Candidate value, as recorded.</param>
    /// <returns><c>true</c> for <see cref="Positive"/> or <see cref="StrongPositive"/>.</returns>
    public static bool IsPositive(string? value) =>
        string.Equals(value, Positive, StringComparison.Ordinal)
        || string.Equals(value, StrongPositive, StringComparison.Ordinal);
}

/// <summary>
/// One recorded event, reduced to the facts the impact rules read. Both a corporate event and an industry/macro
/// event can be expressed this way, so the same arithmetic serves both: the event's category, its words and its
/// measured impact, and nothing else. The event date is deliberately absent — recency changes when an event is
/// shown, not what its impact is.
/// </summary>
/// <param name="EventType">Event category as recorded (Earnings, M&amp;A, Regulatory, Macro, ...).</param>
/// <param name="Title">Headline of the event.</param>
/// <param name="Summary">Narrative summary of the event, searched together with the title for thesis relevance.</param>
/// <param name="RecordedClassification">Classification stored with the event, which may be unknown or blank.</param>
/// <param name="ConfidenceImpact">Recorded movement of the opportunity confidence score, in points.</param>
/// <param name="RiskImpact">Recorded movement of the opportunity risk score, in points.</param>
/// <param name="ExpectationImpact">Recorded movement of the opportunity's expectations, in points.</param>
public sealed record EventImpactSignal(
    string EventType,
    string Title,
    string Summary,
    string RecordedClassification,
    decimal ConfidenceImpact,
    decimal RiskImpact,
    decimal ExpectationImpact)
{
    /// <summary>
    /// Reduces a recorded <see cref="CorporateEvent"/> to the facts the impact rules read. Every measured impact is
    /// carried across unchanged; the classification keeps whatever the connector or analyst recorded, including a
    /// value this build does not recognise, so the assessment can say the record is unclassified rather than lose it.
    /// </summary>
    /// <param name="corporateEvent">Recorded corporate event.</param>
    /// <returns>The signal the calculator reads.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="corporateEvent"/> is null.</exception>
    public static EventImpactSignal FromCorporateEvent(CorporateEvent corporateEvent)
    {
        ArgumentNullException.ThrowIfNull(corporateEvent);

        return new EventImpactSignal(
            EventType: corporateEvent.EventType,
            Title: corporateEvent.Title,
            Summary: corporateEvent.Summary,
            RecordedClassification: corporateEvent.ImpactClassification,
            ConfidenceImpact: corporateEvent.ConfidenceImpact,
            RiskImpact: corporateEvent.RiskImpact,
            ExpectationImpact: corporateEvent.ExpectationImpact);
    }

    /// <summary>
    /// Reduces a recorded <see cref="IndustryEvent"/> to the facts the impact rules read. An industry event records
    /// a classification but no measured movement (PIQ 05 keeps macro events qualitative), so its three impacts are
    /// zero: the magnitude is then 0 and the recorded classification alone drives the assessment. That is the honest
    /// reading of "no movement was measured", not a guess at one.
    /// </summary>
    /// <param name="industryEvent">Recorded industry or macroeconomic event.</param>
    /// <returns>The signal the calculator reads.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="industryEvent"/> is null.</exception>
    public static EventImpactSignal FromIndustryEvent(IndustryEvent industryEvent)
    {
        ArgumentNullException.ThrowIfNull(industryEvent);

        return new EventImpactSignal(
            EventType: industryEvent.EventType,
            Title: industryEvent.Title,
            Summary: industryEvent.Summary,
            RecordedClassification: industryEvent.ImpactClassification,
            ConfidenceImpact: 0m,
            RiskImpact: 0m,
            ExpectationImpact: 0m);
    }
}

/// <summary>
/// What one event impact assessment produced. The classification, the magnitude and the adjustments are facts
/// derived from the recorded event, and the rationale explains them from the same numbers — PIQ never narrates a
/// score it did not compute (AGENTS.md §1).
/// </summary>
/// <param name="Classification">The recorded classification when it was known, otherwise the derived one.</param>
/// <param name="Magnitude">How material the event is, 0-100, where 100 is a full material band.</param>
/// <param name="RequiresNotification">Whether a material negative event must be surfaced, not only recorded.</param>
/// <param name="ImpactedAssumptionIds">Thesis assumptions that share a significant token with the event, ascending.</param>
/// <param name="RiskAdjustment">Points to add to the persisted opportunity risk composite score.</param>
/// <param name="ConfidenceAdjustment">Points to add to the persisted opportunity confidence composite score.</param>
/// <param name="Rationale">Explanation of the classification, magnitude and notification decision.</param>
public sealed record EventImpactAssessment(
    string Classification,
    decimal Magnitude,
    bool RequiresNotification,
    IReadOnlyList<Guid> ImpactedAssumptionIds,
    decimal RiskAdjustment,
    decimal ConfidenceAdjustment,
    string Rationale);

/// <summary>
/// Classifies the impact of a recorded corporate, industry or macro event on an opportunity (WI-0029, PIQ 02 Event
/// Impact Classification). The calculation is deliberately arithmetic: a materiality band, the sign of the recorded
/// movement and the words the event shares with the thesis's assumptions. The recorded classification is never
/// overruled — a platform may explain a decision, it may not silently re-decide one — and an event with no measurable
/// movement yields magnitude 0 and no adjustments rather than an invented number.
/// </summary>
/// <remarks>
/// The adjustments this returns are <em>intents</em>, applied by the recalibration service to the persisted composite
/// scores; the calculator itself persists nothing. Because the magnitude is clamped to 0-100 before the adjustment is
/// derived, the adjustment is bounded by construction: at most a quarter of the band (25 points) for a negative event
/// and an eighth (12.5 points) for a positive one.
/// </remarks>
public static class EventImpactCalculator
{
    /// <summary>
    /// A movement this share of the material band is a full-scale event. The band is 25 points of the 0-100 composite
    /// scores, so a 25-point movement is magnitude 100 and a 10-point movement is magnitude 40, which is exactly the
    /// point at which a negative event becomes notifiable. Naming the band once keeps the magnitude, the notification
    /// threshold and the adjustments on the same measurement.
    /// </summary>
    public const decimal MaterialBandPoints = 25m;

    /// <summary>
    /// Magnitude at or above which a negative event is notified, not just recorded. Forty is the magnitude of a
    /// 10-point movement: a tenth of the composite scale is already material enough that silence would be a decision.
    /// </summary>
    public const decimal NotificationThreshold = 40m;

    /// <summary>
    /// Shortest token that counts as significant when matching an event to an assumption. Three letters or fewer is
    /// where the articles, prepositions and abbreviations live ("the", "and", "a", "AI", "US"), and those overlap by
    /// coincidence rather than by meaning, so a match on one is not evidence that the event touches the assumption.
    /// </summary>
    public const int MinimumTokenLength = 4;

    /// <summary>Magnitude at or above which a derived classification is upgraded to its strong form.</summary>
    private const decimal StrongUpgradeMagnitude = 75m;

    /// <summary>Divisor that turns a negative magnitude into a risk/confidence adjustment (a quarter of the band).</summary>
    private const decimal NegativeAdjustmentDivisor = 4m;

    /// <summary>Divisor that turns a positive magnitude into a risk/confidence adjustment (an eighth of the band).</summary>
    private const decimal PositiveAdjustmentDivisor = 8m;

    /// <summary>
    /// Words that carry no thesis meaning on their own. They are common in both an event summary and an assumption
    /// statement, so an overlap on one proves nothing; a match must survive the stopword filter to count as evidence
    /// that the event bears on the assumption. The set is short and explicit rather than a full English stemmer: PIQ
    /// needs a conservative match, and a larger list would start dropping words that do carry meaning.
    /// </summary>
    private static readonly HashSet<string> Stopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "that", "this", "with", "from", "have", "will", "their", "there", "which", "would", "could", "should",
        "being", "those", "these", "than", "then", "they", "them", "were", "what", "when", "your", "about", "after",
        "before", "into", "over", "under", "more", "most", "less", "also", "such", "only", "because", "between",
        "during", "while", "where", "other", "some", "both", "each", "very", "much", "many",
    };

    /// <summary>
    /// Assesses one recorded event against a thesis's assumptions.
    /// </summary>
    /// <param name="signal">The event, reduced to the facts the impact rules read.</param>
    /// <param name="assumptions">Assumptions recorded against the thesis, in any order.</param>
    /// <returns>The classification, magnitude, notification decision, impacted assumptions and score adjustments.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="signal"/> or <paramref name="assumptions"/> is null.</exception>
    public static EventImpactAssessment Assess(EventImpactSignal signal, IEnumerable<Assumption> assumptions)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(assumptions);

        var magnitude = ComputeMagnitude(signal);
        var classification = ResolveClassification(signal, magnitude);
        var impactedAssumptionIds = FindImpactedAssumptionIds(signal, assumptions);
        var (riskAdjustment, confidenceAdjustment) = ComputeAdjustments(classification, magnitude);
        var requiresNotification =
            EventImpactClassification.IsNegative(classification) && magnitude >= NotificationThreshold;

        return new EventImpactAssessment(
            Classification: classification,
            Magnitude: magnitude,
            RequiresNotification: requiresNotification,
            ImpactedAssumptionIds: impactedAssumptionIds,
            RiskAdjustment: riskAdjustment,
            ConfidenceAdjustment: confidenceAdjustment,
            Rationale: BuildRationale(classification, magnitude, impactedAssumptionIds.Count, requiresNotification));
    }

    /// <summary>
    /// The largest recorded movement, expressed as a share of the material band and clamped to 0-100. The largest of
    /// the three impacts is used, not their sum: an event that moves confidence by 20 points is material even if its
    /// risk and expectation movements cancel out, and summing would let two opposite movements hide a large one.
    /// </summary>
    private static decimal ComputeMagnitude(EventImpactSignal signal)
    {
        var largestMovement = Math.Max(
            Math.Abs(signal.ConfidenceImpact),
            Math.Max(Math.Abs(signal.RiskImpact), Math.Abs(signal.ExpectationImpact)));

        var scaled = largestMovement / MaterialBandPoints * 100m;

        return Math.Round(Math.Clamp(scaled, 0m, 100m), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The classification the assessment reports. A recorded value from the five-level scale wins: the analyst or
    /// connector that classified the event saw evidence this calculation does not have, and a platform that
    /// re-decided its own recorded classifications could not be audited. Only an unknown or blank value is derived,
    /// from the sign of the three recorded impacts, and only a material movement is upgraded to the strong form.
    /// </summary>
    private static string ResolveClassification(EventImpactSignal signal, decimal magnitude)
    {
        if (EventImpactClassification.IsKnown(signal.RecordedClassification))
        {
            return signal.RecordedClassification;
        }

        var signedSum = signal.ConfidenceImpact + signal.RiskImpact + signal.ExpectationImpact;

        if (signedSum > 0m)
        {
            return magnitude >= StrongUpgradeMagnitude
                ? EventImpactClassification.StrongPositive
                : EventImpactClassification.Positive;
        }

        if (signedSum < 0m)
        {
            return magnitude >= StrongUpgradeMagnitude
                ? EventImpactClassification.StrongNegative
                : EventImpactClassification.Negative;
        }

        // A zero sum with large opposing movements is still neutral: the movement cancelled, so nothing was decided.
        return EventImpactClassification.Neutral;
    }

    /// <summary>
    /// The points the recalibration service adds to the persisted composite scores. A negative event raises risk and
    /// cuts confidence by a quarter of its magnitude; a positive event lowers risk and raises confidence by an eighth.
    /// The asymmetry is deliberate: harm propagates further than benefit, so a negative event of the same magnitude
    /// moves the scores twice as far. Magnitude is already clamped to 0-100, so the result is bounded by construction.
    /// </summary>
    private static (decimal RiskAdjustment, decimal ConfidenceAdjustment) ComputeAdjustments(
        string classification,
        decimal magnitude)
    {
        if (EventImpactClassification.IsNegative(classification))
        {
            var adjustment = Round(magnitude / NegativeAdjustmentDivisor);
            return (RiskAdjustment: adjustment, ConfidenceAdjustment: -adjustment);
        }

        if (EventImpactClassification.IsPositive(classification))
        {
            var adjustment = Round(magnitude / PositiveAdjustmentDivisor);
            return (RiskAdjustment: -adjustment, ConfidenceAdjustment: adjustment);
        }

        return (RiskAdjustment: 0m, ConfidenceAdjustment: 0m);
    }

    /// <summary>
    /// The assumptions the event bears on, by shared significant token, ascending by identifier. Matching is a set
    /// intersection of the words in the assumption's statement and the words in the event's title and summary. No
    /// match returns an empty list: that is a fact about the recorded evidence, and inventing a link to the nearest
    /// assumption would turn a keyword into a thesis claim.
    /// </summary>
    private static IReadOnlyList<Guid> FindImpactedAssumptionIds(
        EventImpactSignal signal,
        IEnumerable<Assumption> assumptions)
    {
        var eventTokens = CollectSignificantTokens(signal.Title, signal.Summary);
        if (eventTokens.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var impacted = new List<Guid>();
        var seen = new HashSet<Guid>();

        foreach (var assumption in assumptions)
        {
            if (assumption is null)
            {
                continue;
            }

            if (CollectSignificantTokens(assumption.Statement).Overlaps(eventTokens) && seen.Add(assumption.AssumptionId))
            {
                impacted.Add(assumption.AssumptionId);
            }
        }

        impacted.Sort();
        return impacted;
    }

    /// <summary>
    /// The significant tokens of one text: split on every character that is not a letter or a digit, compared
    /// ordinal-ignore-case, with short tokens and stopwords dropped. Splitting on punctuation rather than on spaces
    /// means "hyperscaler-backed" and "hyperscaler" match, which is what a reader would expect.
    /// </summary>
    private static HashSet<string> CollectSignificantTokens(params string?[] texts)
    {
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var text in texts)
        {
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            var start = -1;
            for (var index = 0; index < text.Length; index++)
            {
                if (char.IsLetterOrDigit(text[index]))
                {
                    if (start < 0)
                    {
                        start = index;
                    }

                    continue;
                }

                if (start >= 0)
                {
                    AddToken(text.AsSpan(start, index - start), tokens);
                    start = -1;
                }
            }

            if (start >= 0)
            {
                AddToken(text.AsSpan(start), tokens);
            }
        }

        return tokens;
    }

    /// <summary>Adds one token when it is long enough and not a stopword.</summary>
    private static void AddToken(ReadOnlySpan<char> token, HashSet<string> tokens)
    {
        if (token.Length < MinimumTokenLength)
        {
            return;
        }

        var word = new string(token);
        if (!Stopwords.Contains(word))
        {
            tokens.Add(word);
        }
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// The explanation that travels with the assessment, built from the same numbers it reports so the two cannot
    /// disagree. It names the classification, the magnitude, how many assumptions were touched and whether the event
    /// must be surfaced — the four things a reader needs to act on the event without re-deriving it.
    /// </summary>
    private static string BuildRationale(
        string classification,
        decimal magnitude,
        int impactedAssumptionCount,
        bool requiresNotification)
    {
        var summary = string.Create(
            CultureInfo.InvariantCulture,
            $"Classified {classification} at magnitude {magnitude:0.##}; {impactedAssumptionCount} assumption(s) impacted by shared significant tokens.");

        if (!requiresNotification)
        {
            return summary + " No notification is required.";
        }

        return summary + string.Create(
            CultureInfo.InvariantCulture,
            $" Notification required: a negative event at or above the {NotificationThreshold:0.##} notification threshold must be visible, not only recorded.");
    }
}
