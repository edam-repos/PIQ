using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One scenario composite as the buy arithmetic reads it (<c>WAVE-4.6</c>, <c>WI-0250</c>): the recorded case and the number
/// the assessment stored for it.
/// </summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Composite">The scenario composite the assessment recorded.</param>
public sealed record ValuationScenarioComposite(ValuationScenarioKind Kind, decimal Composite);

/// <summary>
/// One scenario's maximum price (<c>WAVE-4.6</c>, <c>WI-0250</c>, PIQ 09 §5.4): the recorded composite, the margin the set
/// authored, and the price the two multiply to.
/// </summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Composite">The scenario composite the assessment recorded.</param>
/// <param name="MaximumPrice">That composite less the authored margin, to four decimals.</param>
public sealed record ValuationScenarioMaximumPrice(
    ValuationScenarioKind Kind,
    decimal Composite,
    decimal MaximumPrice);

/// <summary>
/// The recorded composites and the facts the buy arithmetic reads (<c>WAVE-4.6</c>, <c>WI-0250</c>): the assessment's
/// weighted value and scenario composites, the margin authored in the set the assessment names, and the last recorded close.
/// </summary>
/// <remarks>
/// <b>Nothing here is the platform's.</b> The composites are the recorded assessment's, the margin is the set's authored
/// number, and the close is a recorded bar. The calculator introduces no parameter of its own — it multiplies and
/// subtracts (<c>DEC-111</c>).
/// </remarks>
/// <param name="WeightedValue">The recorded probability-weighted value, or <c>null</c> when the assessment assessed nothing.</param>
/// <param name="Scenarios">The recorded scenario composites, one per scenario kind.</param>
/// <param name="MarginOfSafety">The margin the set the assessment names authored, or <c>null</c> when it cannot be read.</param>
/// <param name="AssumptionSetVersion">Version of the set the margin came from, served with the answer.</param>
/// <param name="AssumptionSetFingerprint">Digest of that set's content, served with the answer.</param>
/// <param name="LastClose">The last recorded close, or <c>null</c> when no bar is recorded.</param>
/// <param name="LastSession">The session the close belongs to, or <c>null</c>.</param>
public sealed record ValuationMaximumPriceInputs(
    decimal? WeightedValue,
    IReadOnlyList<ValuationScenarioComposite> Scenarios,
    decimal? MarginOfSafety,
    int AssumptionSetVersion,
    string AssumptionSetFingerprint,
    decimal? LastClose,
    DateTime? LastSession)
{
    /// <summary>The composite of one kind, or <c>null</c> when the assessment recorded none.</summary>
    /// <param name="kind">Which kind to read.</param>
    /// <returns>The recorded composite, or <c>null</c>.</returns>
    public ValuationScenarioComposite? Composite(ValuationScenarioKind kind) =>
        Scenarios.FirstOrDefault(scenario => scenario.Kind == kind);
}

/// <summary>
/// PIQ 09 §5.4's buy arithmetic as the platform serves it (<c>WAVE-4.6</c>, <c>WI-0250</c>, <c>DEC-185</c>): the maximum
/// price at the recorded weighted value and at each recorded scenario composite, the last close the record holds, and the
/// distance between the two stated as a distance with the direction named as a word.
/// </summary>
/// <param name="IsAssessable">Whether a maximum price was computed.</param>
/// <param name="WeightedValue">The recorded weighted value the headline multiplied, or <c>null</c>.</param>
/// <param name="MarginOfSafety">The authored margin the answer used, or <c>null</c> when it could not be read.</param>
/// <param name="MaximumPrice">The headline: the weighted value less the authored margin, or <c>null</c>.</param>
/// <param name="Scenarios">One maximum price per recorded scenario composite.</param>
/// <param name="LastClose">The last recorded close, or <c>null</c> when no bar is recorded.</param>
/// <param name="LastSession">The session the close belongs to, or <c>null</c>.</param>
/// <param name="DistanceAmount">The maximum price less the last close, as an amount, or <c>null</c>.</param>
/// <param name="DistancePercent">That amount as a percentage of the last close, or <c>null</c>.</param>
/// <param name="DistanceDirection">
/// The direction as a word — <c>above</c>, <c>below</c> or <c>level</c> — or <c>null</c> when there is no distance. Never an
/// adjective such as <i>cheap</i> or <i>expensive</i>: the platform holds no view of either (<c>DEC-185</c> point 2).
/// </param>
/// <param name="DistanceStatement">One sentence saying what the distance is, and what it is not.</param>
/// <param name="Guidance">PIQ 09 §5.4's two bands as guidance text, never as a default (<c>DEC-185</c> point 3).</param>
/// <param name="Disclosure">The sentence every valuation answer carries: whose numbers these are, and that none is a recommendation.</param>
/// <param name="Basis">The set the margin came from, so the arithmetic is attributable without re-deriving it.</param>
/// <param name="Note">What a maximum price is, and what it is not.</param>
/// <param name="Refusal">Why no maximum price was computed, or <c>null</c> when one was.</param>
public sealed record ValuationMaximumPriceModel(
    bool IsAssessable,
    decimal? WeightedValue,
    decimal? MarginOfSafety,
    decimal? MaximumPrice,
    IReadOnlyList<ValuationScenarioMaximumPrice> Scenarios,
    decimal? LastClose,
    DateTime? LastSession,
    decimal? DistanceAmount,
    decimal? DistancePercent,
    string? DistanceDirection,
    string DistanceStatement,
    string Guidance,
    string Disclosure,
    string Basis,
    string Note,
    string? Refusal);

/// <summary>
/// PIQ 09 §5.4's margin-of-safety arithmetic over the analyst's own numbers (<c>WAVE-4.6</c>, <c>WI-0250</c>,
/// <c>DEC-185</c>): <c>maximum price = composite × (1 − margin)</c>, per scenario and for the recorded weighted value, with
/// the last recorded close beside it and the distance between them labelled a distance.
/// </summary>
/// <remarks>
/// <para>
/// <b>It multiplies; it chooses nothing.</b> The composite is the recorded assessment's, the margin is the set's authored
/// number, and the close is a recorded bar. The only numbers this type introduces are the products and the difference, and
/// the document's own uncertainty bands travel as <b>text</b>: a default margin would be the platform choosing the
/// analyst's risk appetite, which is the one thing §5.4 says it does not do.
/// </para>
/// <para>
/// <b>The distance is a fact about two recorded numbers.</b> It is served as an amount and a percentage with a direction
/// word, and the sentence beside it says <i>distance</i> and says what it is not. No property here is named a target, a
/// recommendation or a rating: a maximum price is arithmetic, and a distance is not a signal.
/// </para>
/// <para>
/// <b>A margin outside <c>(0, 1)</c> is refused, not extrapolated.</b> The authoring rules refuse it at the set
/// (<c>DEC-185</c> point 7), and this calculator refuses it again because a set recorded before that rule still exists: a
/// margin of zero states no margin of safety at all, and a margin of one makes the maximum price zero — neither is a price
/// the analyst can have meant.
/// </para>
/// </remarks>
public static class ValuationMaximumPriceCalculator
{
    /// <summary>Decimal places a served money value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>Decimal places a served percentage carries.</summary>
    public const int PercentDecimalPlaces = 4;

    /// <summary>The direction word served when the maximum price is above the last close.</summary>
    public const string DirectionAbove = "above";

    /// <summary>The direction word served when the maximum price is below the last close.</summary>
    public const string DirectionBelow = "below";

    /// <summary>The direction word served when the two are equal to the served precision.</summary>
    public const string DirectionLevel = "level";

    /// <summary>
    /// The document's two uncertainty bands, as guidance text and never as a value the platform applies
    /// (<c>DEC-185</c> point 3).
    /// </summary>
    public const string GuidanceBands =
        "PIQ 09 §5.4 states two bands as guidance only — 10–15% for a stable business and 25–35% for a volatile one. They are " +
        "text in the form, never a default the platform applies: the margin above is the analyst's own number, and the " +
        "platform applies no band of its own.";

    /// <summary>
    /// The sentence every maximum-price answer carries: whose number it is, and that it is not a recommendation
    /// (<c>DEC-111</c>, <c>DEC-173</c>).
    /// </summary>
    public const string Disclosure =
        "The maximum price is the multiplication of the analyst's own inputs — the composite the assessment recorded and the " +
        "margin of safety the analyst authored — and the platform recommends nothing.";

    /// <summary>What a maximum price is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A maximum price is a composite less the margin of safety its author stated: the platform chose neither number, and " +
        "the close beside it is a recorded fact. The distance between them is arithmetic — two recorded numbers, subtracted " +
        "and divided — and it is not a signal, a target or a view about whether the price is attractive.";

    /// <summary>What the answer says when there is no close to measure the distance against.</summary>
    public const string NoCloseStatement =
        "No daily bar is recorded for this opportunity, so the distance from the last close is absent rather than zero: the " +
        "maximum price is still the recorded composite less the authored margin, and it is served without a distance.";

    /// <summary>
    /// Computes the maximum price for the recorded weighted value and for each recorded scenario, with the last close and the
    /// distance beside them.
    /// </summary>
    /// <param name="inputs">The recorded composites, the authored margin and the last close.</param>
    /// <returns>The maximum prices, or the refusal that stopped them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inputs"/> is null.</exception>
    public static ValuationMaximumPriceModel Compute(ValuationMaximumPriceInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var basis = Basis(inputs);

        if (inputs.MarginOfSafety is not { } margin)
        {
            return Refused(
                inputs,
                basis,
                "The margin of safety the assessment's set authored cannot be read, so there is no multiplier to apply: the " +
                "maximum price is never computed from a margin the platform supplied.");
        }

        if (margin <= 0m || margin >= 1m)
        {
            return Refused(
                inputs,
                basis,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The authored margin of safety is {margin:0.####}, which is outside (0, 1): a margin of zero states no margin of safety at all, and a margin of one would make the maximum price zero. Neither is a price, so none is computed — the set is re-authored rather than re-priced by the platform."));
        }

        if (inputs.WeightedValue is not { } weightedValue)
        {
            return Refused(
                inputs,
                basis,
                "The recorded assessment holds no probability-weighted value — no scenario produced a composite — so there is " +
                "nothing for the margin to be taken from. An absent value is not a zero and no maximum price is invented.");
        }

        var maximumPrice = Round(weightedValue * (1m - margin), ValueDecimalPlaces);

        var scenarios = inputs.Scenarios
            .OrderBy(scenario => scenario.Kind)
            .Select(scenario => new ValuationScenarioMaximumPrice(
                scenario.Kind,
                scenario.Composite,
                Round(scenario.Composite * (1m - margin), ValueDecimalPlaces)))
            .ToArray();

        var (amount, percent, direction, statement) = Distance(maximumPrice, inputs);

        return new ValuationMaximumPriceModel(
            true,
            weightedValue,
            margin,
            maximumPrice,
            scenarios,
            inputs.LastClose,
            inputs.LastSession,
            amount,
            percent,
            direction,
            statement,
            GuidanceBands,
            Disclosure,
            basis,
            $"{MethodNote} {GuidanceBands}",
            null);
    }

    /// <summary>
    /// Why the inputs cannot produce a maximum price, or <c>null</c> when they can: an unreadable margin and a margin outside
    /// <c>(0, 1)</c> are the two the arithmetic will not work around.
    /// </summary>
    /// <param name="inputs">The inputs to inspect.</param>
    /// <returns>The one sentence that refuses the inputs, or <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">The inputs are null.</exception>
    public static string? Refusal(ValuationMaximumPriceInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        if (inputs.MarginOfSafety is not { } margin)
        {
            return "The margin of safety the assessment's set authored cannot be read.";
        }

        if (margin <= 0m || margin >= 1m)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The authored margin of safety is {margin:0.####}, which is outside (0, 1).");
        }

        return inputs.WeightedValue is null
            ? "The recorded assessment holds no probability-weighted value."
            : null;
    }

    /// <summary>
    /// The distance between the maximum price and the last close: the amount, the percentage, the direction as a word, and one
    /// sentence that labels it a distance. Absent — never zero — when the record holds no close.
    /// </summary>
    private static (decimal? Amount, decimal? Percent, string? Direction, string Statement) Distance(
        decimal maximumPrice,
        ValuationMaximumPriceInputs inputs)
    {
        if (inputs.LastClose is not { } close || close <= 0m)
        {
            return (null, null, null, NoCloseStatement);
        }

        var amount = Round(maximumPrice - close, ValueDecimalPlaces);
        var percent = Round(amount / close * 100m, PercentDecimalPlaces);

        var direction = amount > 0m ? DirectionAbove : amount < 0m ? DirectionBelow : DirectionLevel;

        var statement = direction == DirectionLevel
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"The maximum price of {maximumPrice:0.0000} equals the last recorded close of {close:0.0000}. That is a distance of zero between two recorded numbers, and it is not a signal.")
            : string.Create(
                CultureInfo.InvariantCulture,
                $"The maximum price of {maximumPrice:0.0000} sits {Math.Abs(percent):0.0000}% {direction} the last recorded close of {close:0.0000} (a distance of {Math.Abs(amount):0.0000} per share). That is a distance between two recorded numbers, and it is not a signal.");

        return (amount, percent, direction, statement);
    }

    private static ValuationMaximumPriceModel Refused(
        ValuationMaximumPriceInputs inputs,
        string basis,
        string refusal) =>
        new(
            false,
            inputs.WeightedValue,
            inputs.MarginOfSafety,
            null,
            [],
            inputs.LastClose,
            inputs.LastSession,
            null,
            null,
            null,
            NoCloseStatement,
            GuidanceBands,
            Disclosure,
            basis,
            $"{MethodNote} No arithmetic was performed: {refusal}",
            refusal);

    /// <summary>
    /// The set the margin came from, named in the answer: the assessment's own row names the set id and version, and this
    /// sentence says which version's margin the multiplication used.
    /// </summary>
    private static string Basis(ValuationMaximumPriceInputs inputs)
    {
        var fingerprint = inputs.AssumptionSetFingerprint.Length > 12
            ? $"{inputs.AssumptionSetFingerprint[..12]}…"
            : inputs.AssumptionSetFingerprint;

        return string.Format(
            CultureInfo.InvariantCulture,
            "The margin of safety authored in assumption set version {0} (fingerprint {1}), applied to the composites the " +
            "recorded assessment holds. The platform chose neither the composite nor the margin, and the last close is the " +
            "most recent recorded session.",
            inputs.AssumptionSetVersion,
            fingerprint);
    }

    private static decimal Round(decimal value, int decimalPlaces) =>
        Math.Round(value, decimalPlaces, MidpointRounding.AwayFromZero);
}
