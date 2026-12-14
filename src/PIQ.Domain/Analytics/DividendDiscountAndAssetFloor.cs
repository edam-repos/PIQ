using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One scenario's Gordon growth value (<c>WAVE-4.4</c>, <c>WI-0247</c>, PIQ 09 §3.3): the trailing dividend grown once, divided
/// by the discount rate less the authored dividend growth — or the reason there is none.
/// </summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Probability">The authored probability, carried so the composite does not look it up.</param>
/// <param name="DividendGrowthRate">The authored dividend growth rate.</param>
/// <param name="DiscountRate">The authored discount rate.</param>
/// <param name="TrailingDividend">Dividends recorded per share over the trailing twelve months, or <c>null</c>.</param>
/// <param name="NextDividend">The trailing dividend grown once, or <c>null</c>.</param>
/// <param name="PerShareValue">The Gordon value, or <c>null</c> when the scenario is absent.</param>
/// <param name="Absence">Why the scenario has no value, or <c>null</c> when it has one.</param>
public sealed record DividendDiscountValue(
    ValuationScenarioKind Kind,
    decimal Probability,
    decimal DividendGrowthRate,
    decimal DiscountRate,
    decimal? TrailingDividend,
    decimal? NextDividend,
    decimal? PerShareValue,
    string? Absence)
{
    /// <summary>Whether the scenario produced a value.</summary>
    public bool IsAssessable => Absence is null;
}

/// <summary>
/// The dividend discount model over the recorded dividend events (<c>WAVE-4.4</c>, <c>WI-0247</c>).
/// </summary>
/// <param name="Method">The method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="TrailingDividend">The trailing-twelve-month dividend per share, or <c>null</c>.</param>
/// <param name="DividendSource">Which recorded source the dividend came from, or <c>null</c>.</param>
/// <param name="Scenarios">One row per authored scenario.</param>
/// <param name="Basis">Where the dividend came from.</param>
/// <param name="Note">What the method is, and what it is not.</param>
public sealed record DividendDiscountModel(
    string Method,
    decimal? TrailingDividend,
    string? DividendSource,
    IReadOnlyList<DividendDiscountValue> Scenarios,
    string Basis,
    string Note);

/// <summary>
/// PIQ 09 §3.3's dividend discount model (<c>WAVE-4.4</c>, <c>WI-0247</c>): Gordon growth over the recorded trailing dividend.
/// </summary>
/// <remarks>
/// <para>
/// <b>A non-payer is not worth zero.</b> No recorded dividend in the trailing year is an <b>absence</b> naming that fact — the
/// honest answer for the growth companies the document says the model does not suit — never a value of nought.
/// </para>
/// <para>
/// <b>`r ≤ g` has no finite value.</b> When a scenario's discount rate is at or below its dividend growth rate the row is an
/// absence naming both rates, because the denominator is zero or negative.
/// </para>
/// </remarks>
public static class DividendDiscountCalculator
{
    /// <summary>Decimal places a served value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>What the method is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "The dividend discount model values the dividends the record holds, grown at the analyst's own rate and discounted at " +
        "the analyst's own rate: it is arithmetic over authored inputs, not a forecast, and a company that pays nothing is an " +
        "absence rather than a zero.";

    /// <summary>
    /// Computes the Gordon value for every authored scenario.
    /// </summary>
    /// <param name="inputs">The record's aggregates and the authored set.</param>
    /// <returns>One value or named absence per scenario.</returns>
    /// <exception cref="ArgumentNullException">The inputs are null.</exception>
    public static DividendDiscountModel Compute(ValuationMethodInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var dividend = inputs.Aggregates.DividendsPerShare is > 0m ? inputs.Aggregates.DividendsPerShare : null;

        var scenarios = inputs.Scenarios
            .OrderBy(scenario => scenario.Kind)
            .Select(scenario => Value(inputs, scenario, dividend))
            .ToArray();

        return new DividendDiscountModel(
            ValuationMethods.DividendDiscount,
            Round(dividend),
            inputs.Aggregates.DividendsSource,
            scenarios,
            dividend is null
                ? "No dividend per share is recorded for the trailing twelve months, by the statement line or by the bar events."
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"The trailing dividend of {dividend.Value:0.####} per share comes from {inputs.Aggregates.DividendsSource}, over the twelve months ending at the latest recorded session."),
            MethodNote);
    }

    private static DividendDiscountValue Value(
        ValuationMethodInputs inputs,
        ValuationScenarioParameters scenario,
        decimal? dividend)
    {
        if (dividend is null)
        {
            return Missing(scenario, null, null,
                "No dividend is recorded for this ticker in the trailing twelve months: a non-payer is not a zero, and the dividend discount model does not apply.");
        }

        var next = dividend.Value * (1m + scenario.DividendGrowthRate);

        if (scenario.DiscountRate <= scenario.DividendGrowthRate)
        {
            return Missing(scenario, Round(dividend), Round(next),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The {scenario.Kind} scenario discounts at {scenario.DiscountRate:0.000000} while its dividend grows at {scenario.DividendGrowthRate:0.000000}: the model divides by the difference, which is not positive."));
        }

        var value = next / (scenario.DiscountRate - scenario.DividendGrowthRate);

        return new DividendDiscountValue(
            scenario.Kind,
            scenario.Probability,
            scenario.DividendGrowthRate,
            scenario.DiscountRate,
            Round(dividend),
            Round(next),
            Round(value),
            null);
    }

    private static DividendDiscountValue Missing(
        ValuationScenarioParameters scenario,
        decimal? dividend,
        decimal? next,
        string absence) =>
        new(
            scenario.Kind,
            scenario.Probability,
            scenario.DividendGrowthRate,
            scenario.DiscountRate,
            dividend,
            next,
            null,
            absence);

    private static decimal? Round(decimal? value) =>
        value is { } number ? Math.Round(number, ValueDecimalPlaces, MidpointRounding.AwayFromZero) : null;
}

/// <summary>
/// The asset-based net tangible value (<c>WAVE-4.4</c>, <c>WI-0247</c>, PIQ 09 §3.4): total assets less total liabilities, less
/// the analyst's authored preferred equity and intangibles, divided by the share count.
/// </summary>
/// <param name="Method">The method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="TotalAssets">Total assets at the latest recorded period end, or <c>null</c>.</param>
/// <param name="TotalLiabilities">Total liabilities at the latest recorded period end, or <c>null</c>.</param>
/// <param name="PreferredEquity">The authored preferred equity deducted, or <c>null</c> when the set stated none.</param>
/// <param name="Intangibles">The authored intangibles deducted, or <c>null</c> when the set stated none.</param>
/// <param name="NetTangibleAssets">Assets less liabilities less the two deductions, or <c>null</c>.</param>
/// <param name="SharesOutstanding">The share count the value divides by, or <c>null</c>.</param>
/// <param name="PerShareValue">The liquidation floor per share, or <c>null</c>.</param>
/// <param name="Label">The label the answer carries — a <b>liquidation floor</b>, never a going-concern value.</param>
/// <param name="Absence">Why there is no floor, or <c>null</c> when there is one.</param>
public sealed record AssetFloorModel(
    string Method,
    decimal? TotalAssets,
    decimal? TotalLiabilities,
    decimal? PreferredEquity,
    decimal? Intangibles,
    decimal? NetTangibleAssets,
    decimal? SharesOutstanding,
    decimal? PerShareValue,
    string Label,
    string? Absence)
{
    /// <summary>Whether the record and the set support a floor.</summary>
    public bool IsAssessable => Absence is null;
}

/// <summary>
/// PIQ 09 §3.4's net tangible asset value (<c>WAVE-4.4</c>, <c>WI-0247</c>): the record's balance sheet less the two authored
/// deductions, per share.
/// </summary>
/// <remarks>
/// <b>It is a liquidation floor, not a going-concern value.</b> The label says so with every answer, because a company is worth
/// what it earns as much as what it owns — and averaging a floor with going-concern values would be a fourth opinion pretending
/// to be a fourth measurement.
/// </remarks>
public static class AssetFloorCalculator
{
    /// <summary>Decimal places a served value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>The label every answer carries, stated once.</summary>
    public const string Label = "Liquidation floor (net tangible assets per share)";

    /// <summary>What the method is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "This is a liquidation floor: what the recorded balance sheet would leave per share if the intangibles and any " +
        "preferred claim were written off. It is not a going-concern value and it is never averaged into the composite.";

    /// <summary>
    /// Computes the floor from the record's balance sheet and the set's two authored deductions.
    /// </summary>
    /// <param name="inputs">The record's aggregates and the authored set.</param>
    /// <returns>The floor, or the reason it cannot be computed.</returns>
    /// <exception cref="ArgumentNullException">The inputs are null.</exception>
    public static AssetFloorModel Compute(ValuationMethodInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var stocks = inputs.Aggregates.Stocks;

        var missing = new List<string>(3);

        if (stocks?.TotalAssets is not > 0m)
        {
            missing.Add("total assets");
        }

        if (stocks?.TotalLiabilities is null)
        {
            missing.Add("total liabilities");
        }

        if (inputs.Aggregates.SharesOutstanding is not > 0m)
        {
            missing.Add("a share count");
        }

        if (missing.Count > 0)
        {
            return new AssetFloorModel(
                ValuationMethods.AssetBased,
                Round(stocks?.TotalAssets),
                Round(stocks?.TotalLiabilities),
                inputs.PreferredEquity,
                inputs.Intangibles,
                null,
                Round(inputs.Aggregates.SharesOutstanding),
                null,
                Label,
                $"The record does not support a liquidation floor: it lacks {string.Join(", ", missing)}, and a floor computed from the terms that happen to be there would be a different measure.");
        }

        var netTangible = stocks!.TotalAssets!.Value
                          - stocks.TotalLiabilities!.Value
                          - inputs.PreferredEquity
                          - inputs.Intangibles;

        return new AssetFloorModel(
            ValuationMethods.AssetBased,
            Round(stocks.TotalAssets),
            Round(stocks.TotalLiabilities),
            inputs.PreferredEquity,
            inputs.Intangibles,
            Round(netTangible),
            Round(inputs.Aggregates.SharesOutstanding),
            Round(netTangible / inputs.Aggregates.SharesOutstanding!.Value),
            Label,
            null);
    }

    private static decimal? Round(decimal? value) =>
        value is { } number ? Math.Round(number, ValueDecimalPlaces, MidpointRounding.AwayFromZero) : null;
}
