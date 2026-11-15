namespace PIQ.Domain.Analytics;

/// <summary>
/// The three point movements one event recalibration asks the persisted composite scores to make (WI-0029). It is the
/// arithmetic half of the recalibration, separated from the service that applies it so the rule is a pure function
/// that can be read, tested and argued with on its own (AGENTS.md §2).
/// </summary>
/// <param name="OpportunityPoints">Points to add to the opportunity score; negative for a negative event.</param>
/// <param name="RiskPoints">Points to add to the risk score; positive means riskier.</param>
/// <param name="ConfidencePoints">Points to add to the confidence score; negative for a negative event.</param>
public sealed record EventScoreAdjustment(
    decimal OpportunityPoints,
    decimal RiskPoints,
    decimal ConfidencePoints)
{
    /// <summary>A recalibration that moves nothing: the immaterial case, recorded but not applied.</summary>
    public static EventScoreAdjustment None { get; } = new(0m, 0m, 0m);
}

/// <summary>
/// Derives the composite-score movement of an event recalibration from an <see cref="EventImpactAssessment"/>
/// (WI-0029). <see cref="EventImpactCalculator"/> already decided the classification, the magnitude and the risk and
/// confidence intents; this type answers the one question it deliberately leaves open — how far the opportunity
/// score itself should move — and applies the materiality rule that decides whether any of the three move at all.
/// </summary>
/// <remarks>
/// <para>
/// <b>The opportunity delta.</b> The opportunity score moves by a share of the magnitude, with the sign of the
/// classification: a negative event subtracts <see cref="NegativeOpportunityDivisor"/>th of the magnitude (a quarter),
/// a positive one adds <see cref="PositiveOpportunityDivisor"/>th (an eighth), and a neutral one adds nothing. The
/// asymmetry is <see cref="EventImpactCalculator"/>'s own: harm propagates twice as far as benefit, so the two halves
/// of the scale are not mirror images. Because the magnitude is clamped to 0–100 before it reaches this type, the
/// opportunity delta is bounded by construction at 25 points down and 12.5 points up.
/// </para>
/// <para>
/// <b>Materiality.</b> An event is <em>material</em> when the assessment measured a movement <em>and</em> gave it a
/// direction — a non-zero magnitude on the negative or positive half of the scale. Only a material event moves the
/// scores; an immaterial one (no measured movement, or a neutral classification however large its opposing movements)
/// records a recalibration whose three adjustments are zero, so the audit trail says "this event was assessed and
/// decided to change nothing" rather than leaving a silent gap. Notification is a stricter and separate decision: the
/// calculator requires it only for a negative event at or above
/// <see cref="EventImpactCalculator.NotificationThreshold"/>, so a material event may recalibrate without anyone being
/// told, and the scores still move by the arithmetic above.
/// </para>
/// <para>
/// <b>Risk and confidence.</b> Those two intents are <see cref="EventImpactAssessment.RiskAdjustment"/> and
/// <see cref="EventImpactAssessment.ConfidenceAdjustment"/> as the calculator returned them — this type never
/// re-derives them. It only refuses to apply them to an immaterial event.
/// </para>
/// </remarks>
public static class EventScoreAdjustmentCalculator
{
    /// <summary>
    /// Divisor that turns a negative magnitude into opportunity points. A quarter of the magnitude is the same share
    /// <see cref="EventImpactCalculator"/> uses for its risk and confidence intents, so a negative event moves the
    /// three composites by the same distance rather than favouring one of them.
    /// </summary>
    public const decimal NegativeOpportunityDivisor = 4m;

    /// <summary>
    /// Divisor that turns a positive magnitude into opportunity points. An eighth, half the negative share: the
    /// platform records good news at the size it measured and bad news at twice that size.
    /// </summary>
    public const decimal PositiveOpportunityDivisor = 8m;

    /// <summary>
    /// Answers whether an assessment's conclusion is material enough to move the persisted scores: the magnitude must
    /// be greater than zero and the classification must be on one half of the scale. A neutral classification is
    /// immaterial even at magnitude 100, because a movement that cancelled itself decided nothing.
    /// </summary>
    /// <param name="classification">Classification the assessment reported.</param>
    /// <param name="magnitude">Magnitude the assessment measured, 0–100.</param>
    /// <returns><c>true</c> when the event must move the composite scores.</returns>
    public static bool IsMaterial(string? classification, decimal magnitude) =>
        magnitude > 0m &&
        (EventImpactClassification.IsNegative(classification) || EventImpactClassification.IsPositive(classification));

    /// <summary>
    /// The point movements a recalibration applies, given what the assessment concluded.
    /// </summary>
    /// <param name="classification">Classification the assessment reported.</param>
    /// <param name="magnitude">Magnitude the assessment measured, 0–100.</param>
    /// <param name="riskAdjustment">Risk points the calculator returned.</param>
    /// <param name="confidenceAdjustment">Confidence points the calculator returned.</param>
    /// <returns>
    /// The three point movements, all zero when the assessment is not material (see <see cref="IsMaterial"/>).
    /// </returns>
    public static EventScoreAdjustment Compute(
        string? classification,
        decimal magnitude,
        decimal riskAdjustment,
        decimal confidenceAdjustment)
    {
        if (!IsMaterial(classification, magnitude))
        {
            return EventScoreAdjustment.None;
        }

        var opportunityPoints = EventImpactClassification.IsNegative(classification)
            ? -Round(magnitude / NegativeOpportunityDivisor)
            : Round(magnitude / PositiveOpportunityDivisor);

        return new EventScoreAdjustment(opportunityPoints, riskAdjustment, confidenceAdjustment);
    }

    /// <summary>
    /// Rounds half away from zero to two decimals, matching the calculator's rounding so a recalibration's three
    /// adjustments are stated at the same precision as the assessment that produced them.
    /// </summary>
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
