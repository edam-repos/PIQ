using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One authored scenario as a calculator reads it (<c>WAVE-4.4</c>, <c>DEC-181</c>): the probability the composite weights
/// it by, and the four numbers the methods consume.
/// </summary>
/// <param name="Kind">Which case it is: <c>Bear</c>, <c>Base</c> or <c>Bull</c>.</param>
/// <param name="Probability">Probability, in <c>(0, 1]</c>; the three sum to one.</param>
/// <param name="GrowthRate">Growth rate the discounted cash flow projects over the horizon.</param>
/// <param name="DiscountRate">Discount rate every present value divides by.</param>
/// <param name="PeerMultiple">Peer multiple the multiples method applies.</param>
/// <param name="DividendGrowthRate">Dividend growth rate the dividend discount model compounds by.</param>
public sealed record ValuationScenarioParameters(
    ValuationScenarioKind Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal PeerMultiple,
    decimal DividendGrowthRate);

/// <summary>
/// Everything the four methods read, in one value (<c>WAVE-4.4</c>, <c>DEC-181</c>): the record's trailing-twelve-month
/// aggregates and the analyst's authored set, with the set's version and fingerprint so every result is attributable.
/// </summary>
/// <remarks>
/// <para>
/// <b>One shape, four methods.</b> A calculator takes this record and nothing else from the platform: no service, no
/// configuration, no clock. That is what makes a method testable against a hand-computed example and what stops one method
/// reading a parameter another cannot see.
/// </para>
/// <para>
/// <b>The authored numbers are the analyst's.</b> <see cref="AssumptionSetVersion"/> and
/// <see cref="AssumptionSetFingerprint"/> travel with the inputs, so a value computed here can always be traced to the set
/// it came from — the requirement <c>WAVE-4.3</c> recorded and <c>WAVE-4.5</c> will persist.
/// </para>
/// </remarks>
/// <param name="Aggregates">The record's trailing-twelve-month aggregates, share count and last close.</param>
/// <param name="Scenarios">The authored scenarios, one per kind.</param>
/// <param name="HorizonYears">Authored projection horizon, 1–15 years.</param>
/// <param name="TerminalGrowthRate">Authored terminal growth rate.</param>
/// <param name="MarginOfSafety">Authored margin of safety, strictly between 0 and 1 (<c>DEC-185</c> point 7).</param>
/// <param name="PreferredEquity">Authored preferred equity the asset floor deducts.</param>
/// <param name="Intangibles">Authored intangibles the asset floor deducts.</param>
/// <param name="PeerMultipleWeight">Authored weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Authored weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Authored weight of the dividend-discount method.</param>
/// <param name="AssumptionSetVersion">Version of the set the parameters came from.</param>
/// <param name="AssumptionSetFingerprint">Content fingerprint of that version.</param>
public sealed record ValuationMethodInputs(
    ValuationAggregates Aggregates,
    IReadOnlyList<ValuationScenarioParameters> Scenarios,
    int HorizonYears,
    decimal TerminalGrowthRate,
    decimal MarginOfSafety,
    decimal PreferredEquity,
    decimal Intangibles,
    decimal PeerMultipleWeight,
    decimal DiscountedCashFlowWeight,
    decimal DividendDiscountWeight,
    int AssumptionSetVersion,
    string AssumptionSetFingerprint)
{
    /// <summary>The scenario of one kind, or <c>null</c> when the set does not state it.</summary>
    /// <param name="kind">Which kind to read.</param>
    /// <returns>The authored parameters of that scenario.</returns>
    public ValuationScenarioParameters? Scenario(ValuationScenarioKind kind) =>
        Scenarios.FirstOrDefault(scenario => scenario.Kind == kind);

    /// <summary>
    /// What the inputs are, stated once so no calculator paraphrases it: the record's facts, the analyst's numbers and the
    /// version they came from — and nothing the platform chose.
    /// </summary>
    public string Basis
    {
        get
        {
            var fingerprint = AssumptionSetFingerprint.Length > 12
                ? AssumptionSetFingerprint[..12]
                : AssumptionSetFingerprint;

            return string.Format(
                CultureInfo.InvariantCulture,
                "The record's trailing-twelve-month figures ({0}) and the analyst's authored set version {1} " +
                "(fingerprint {2}…). Every rate, multiple, probability, margin and weight is the author's; the platform " +
                "chose none of them.",
                Aggregates.Basis,
                AssumptionSetVersion,
                fingerprint);
        }
    }

    /// <summary>The three authored method weights, in method order.</summary>
    public (decimal PeerMultiple, decimal DiscountedCashFlow, decimal DividendDiscount) Weights =>
        (PeerMultipleWeight, DiscountedCashFlowWeight, DividendDiscountWeight);
}
