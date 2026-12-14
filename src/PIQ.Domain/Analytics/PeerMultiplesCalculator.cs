using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The net-debt bridge an enterprise-value multiple crosses to equity by (<c>WAVE-4.4</c>, <c>WI-0246</c>, <c>DEC-183</c>):
/// the recorded total debt, the recorded cash, and the difference the multiple's enterprise value has taken off it.
/// </summary>
/// <param name="TotalDebt">Total debt at the latest recorded period end, or <c>null</c>.</param>
/// <param name="CashAndEquivalents">Cash and equivalents at the latest recorded period end, or <c>null</c>.</param>
/// <param name="NetDebt">Total debt less cash, or <c>null</c> when either term is absent.</param>
public sealed record PeerMultipleBridge(decimal? TotalDebt, decimal? CashAndEquivalents, decimal? NetDebt)
{
    /// <summary>Whether the bridge has both terms and can be used.</summary>
    public bool IsUsable => NetDebt is not null;
}

/// <summary>
/// One multiple applied to one measure in one scenario (<c>WAVE-4.4</c>, <c>WI-0246</c>): the trailing-twelve-month figure it
/// multiplies, the median it applies, the value that produces, and — for the price multiple — the analyst's own stated
/// multiple beside it.
/// </summary>
/// <param name="Kind">The scenario this row belongs to.</param>
/// <param name="Probability">The authored probability, carried so the composite does not look it up.</param>
/// <param name="Measure">The measure, from <see cref="PeerMeasures"/>.</param>
/// <param name="Metric">The trailing-twelve-month figure the multiple multiplies, or <c>null</c>.</param>
/// <param name="AppliedMultiple">The cohort's median for this measure, or <c>null</c>.</param>
/// <param name="AnalystMultiple">The analyst's stated peer multiple, on the price-multiple row only.</param>
/// <param name="DeviationPercent">How far the analyst's multiple sits from the median, when both exist.</param>
/// <param name="Value">
/// The equity value for a price multiple, or the enterprise value for an enterprise-value multiple — never mixed
/// (<c>DEC-183</c> point 3).
/// </param>
/// <param name="PerShareValue">The value divided by the share count, rounded once.</param>
/// <param name="Label">The measure and its window, such as <c>P/E (trailing twelve months)</c>.</param>
/// <param name="Absence">Why the row has no value, or <c>null</c> when it has one.</param>
public sealed record PeerMultipleValue(
    ValuationScenarioKind Kind,
    decimal Probability,
    string Measure,
    decimal? Metric,
    decimal? AppliedMultiple,
    decimal? AnalystMultiple,
    decimal? DeviationPercent,
    decimal? Value,
    decimal? PerShareValue,
    string Label,
    string? Absence)
{
    /// <summary>Whether the row produced a value.</summary>
    public bool IsAssessable => Absence is null;
}

/// <summary>
/// The multiples method's answer (<c>WAVE-4.4</c>, <c>WI-0246</c>): three measures per authored scenario, each with its value
/// or its named absence, over the cohort the analyst named or the sector the record carries.
/// </summary>
/// <param name="Method">The method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="Bridge">The net-debt bridge the enterprise-value measure uses.</param>
/// <param name="Values">One row per measure per scenario, in scenario then measure order.</param>
/// <param name="Basis">The cohort, its medians and the analyst's multiples, stated so the answer is attributable.</param>
/// <param name="Note">What the method is, and what it is not.</param>
public sealed record PeerMultiplesModel(
    string Method,
    PeerMultipleBridge Bridge,
    IReadOnlyList<PeerMultipleValue> Values,
    string Basis,
    string Note);

/// <summary>
/// PIQ 09 §3.2's comparable-company multiples, per authored scenario, over a cohort (<c>WAVE-4.4</c>, <c>WI-0246</c>,
/// <c>DEC-183</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>Three measures, one cohort.</b> P/E from trailing-twelve-month net income × the cohort's P/E median; P/S from trailing
/// twelve months of revenue × its P/S median; EV/EBITDA from EBITDA × its EV/EBITDA median. The medians are one per measure
/// and are never pooled: the same number means different things for a firm value and a share value.
/// </para>
/// <para>
/// <b>A multiple nobody can check is not a peer multiple.</b> The applied number is always the cohort's median. The analyst's
/// own multiple — the scenario's authored <see cref="ValuationScenarioParameters.PeerMultiple"/> — travels beside the price
/// multiple with its deviation, because that is the number the analyst expects and a reader should see where the applied one
/// came from. When the cohort has no median the row is an <b>absence</b> that names the measure and the analyst's figure; the
/// platform does not apply an uncheckable multiple and call it a comparison.
/// </para>
/// <para>
/// <b>The equity bridge is named, not assumed.</b> P/E and P/S produce an equity value; EV/EBITDA produces an enterprise value,
/// which crosses to equity by subtracting net debt (<c>total debt − cash</c>) from the recorded balance sheet. A missing term
/// is an absence naming that term, never a bridge of zero.
/// </para>
/// </remarks>
public static class PeerMultiplesCalculator
{
    /// <summary>Decimal places a served value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>The window every multiple here is measured over, stated in the label.</summary>
    public const string Window = "trailing twelve months";

    /// <summary>What the method is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A peer multiple is a comparison, not a valuation: it multiplies this record's trailing-twelve-month figure by the " +
        "median of a cohort the analyst named (or the sector the record carries), states the count behind that median, and " +
        "says whether the value it produces is an equity value or an enterprise value. It is backward-looking by construction.";

    /// <summary>
    /// The asymmetry <c>DEC-183</c> point 3 requires every answer to state: two of the measures are equity values, one is a
    /// firm value, and the difference is the net-debt bridge.
    /// </summary>
    public const string BridgeNote =
        "P/E and P/S produce an equity value directly; EV/EBITDA produces an enterprise value, which crosses to equity by " +
        "subtracting net debt (total debt − cash) as recorded. The two are not the same kind of number and are never " +
        "averaged together.";

    /// <summary>
    /// Computes the three measures for every authored scenario.
    /// </summary>
    /// <param name="inputs">The record's aggregates and the authored set.</param>
    /// <param name="cohort">The medians the multiples are applied at.</param>
    /// <returns>One row per measure per scenario, with the bridge and the basis that produced them.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static PeerMultiplesModel Compute(ValuationMethodInputs inputs, PeerMultipleSet cohort)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(cohort);

        var stocks = inputs.Aggregates.Stocks;
        var netDebt = stocks?.TotalDebt is { } debt && stocks?.CashAndEquivalents is { } cash
            ? debt - cash
            : (decimal?)null;

        var bridge = new PeerMultipleBridge(
            Round(stocks?.TotalDebt),
            Round(stocks?.CashAndEquivalents),
            Round(netDebt));

        var scenarios = inputs.Scenarios.OrderBy(scenario => scenario.Kind).ToArray();
        var values = new List<PeerMultipleValue>(scenarios.Length * PeerMeasures.Tracked.Count);

        foreach (var scenario in scenarios)
        {
            values.Add(PriceToEarnings(inputs, cohort, scenario));
            values.Add(PriceToSales(inputs, cohort, scenario));
            values.Add(EnterpriseValueToEbitda(inputs, cohort, scenario, bridge));
        }

        return new PeerMultiplesModel(
            ValuationMethods.PeerMultiples,
            bridge,
            values,
            Basis(inputs, cohort),
            $"{MethodNote} {BridgeNote}");
    }

    private static PeerMultipleValue PriceToEarnings(
        ValuationMethodInputs inputs,
        PeerMultipleSet cohort,
        ValuationScenarioParameters scenario)
    {
        var label = $"{PeerMeasures.PriceToEarnings} ({Window})";
        var netIncome = inputs.Aggregates.NetIncome;

        if (netIncome is not > 0m)
        {
            return Missing(scenario, PeerMeasures.PriceToEarnings, label,
                "The record holds no positive trailing-twelve-month net income, so a price-to-earnings multiple has nothing to multiply.");
        }

        // The analyst's own multiple is a price multiple, so its deviation belongs on this row and nowhere else.
        return Applied(
            inputs,
            cohort,
            scenario,
            PeerMeasures.PriceToEarnings,
            label,
            netIncome.Value,
            scenario.PeerMultiple,
            enterpriseValue: false,
            bridge: null);
    }

    private static PeerMultipleValue PriceToSales(
        ValuationMethodInputs inputs,
        PeerMultipleSet cohort,
        ValuationScenarioParameters scenario)
    {
        var label = $"{PeerMeasures.PriceToSales} ({Window})";
        var revenue = inputs.Aggregates.Revenue;

        return revenue is not > 0m
            ? Missing(scenario, PeerMeasures.PriceToSales, label,
                "The record holds no positive trailing-twelve-month revenue, so a price-to-sales multiple has nothing to multiply.")
            : Applied(inputs, cohort, scenario, PeerMeasures.PriceToSales, label, revenue.Value, null, enterpriseValue: false, bridge: null);
    }

    private static PeerMultipleValue EnterpriseValueToEbitda(
        ValuationMethodInputs inputs,
        PeerMultipleSet cohort,
        ValuationScenarioParameters scenario,
        PeerMultipleBridge bridge)
    {
        var label = $"{PeerMeasures.EnterpriseValueToEbitda} ({Window})";
        var operatingIncome = inputs.Aggregates.OperatingIncome;
        var depreciation = inputs.Aggregates.DepreciationAndAmortization;

        var missing = new List<string>(2);

        if (operatingIncome is null)
        {
            missing.Add("operating income");
        }

        if (depreciation is null)
        {
            missing.Add("depreciation and amortisation");
        }

        if (missing.Count > 0)
        {
            return Missing(scenario, PeerMeasures.EnterpriseValueToEbitda, label,
                $"The record lacks {string.Join(" and ", missing)}, so EBITDA — and therefore an enterprise-value multiple — cannot be computed.");
        }

        var ebitda = operatingIncome!.Value + depreciation!.Value;

        return ebitda is not > 0m
            ? Missing(scenario, PeerMeasures.EnterpriseValueToEbitda, label,
                "The trailing-twelve-month EBITDA is not positive, so an enterprise-value multiple has nothing to multiply.")
            : Applied(inputs, cohort, scenario, PeerMeasures.EnterpriseValueToEbitda, label, ebitda, null, enterpriseValue: true, bridge: bridge);
    }

    private static PeerMultipleValue Applied(
        ValuationMethodInputs inputs,
        PeerMultipleSet cohort,
        ValuationScenarioParameters scenario,
        string measure,
        string label,
        decimal metric,
        decimal? analystMultiple,
        bool enterpriseValue,
        PeerMultipleBridge? bridge)
    {
        var shares = inputs.Aggregates.SharesOutstanding;

        if (shares is not > 0m)
        {
            return Missing(scenario, measure, label,
                "No share count is recorded — neither a filed count nor net income ÷ earnings per share — so the value this multiple produces cannot be converted to a per-share figure.");
        }

        var median = cohort.Median(measure);

        if (median is not { IsAssessable: true, Median: { } applied })
        {
            var reason = median?.Reason ?? "the cohort does not carry this measure";
            var stated = analystMultiple is { } statedMultiple
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $" The analyst stated {statedMultiple:0.####} for this scenario; it is not applied, because a multiple nobody else's record supports is not a peer multiple.")
                : " The analyst stated no multiple for this measure either.";

            return Missing(scenario, measure, label,
                $"No {measure} median is available: {reason}.{stated}");
        }

        var value = metric * applied;
        var deviation = analystMultiple is { } analyst && applied != 0m
            ? Round((analyst - applied) / applied * 100m)
            : (decimal?)null;

        // An enterprise-value multiple must cross to equity before it can be a price per share (DEC-183 point 3). The value
        // the row serves is the measure's own — an enterprise value here, an equity value for the price multiples — and the
        // bridge is what turns it into a share price.
        decimal? equity = value;

        if (enterpriseValue)
        {
            if (bridge is not { IsUsable: true } usable)
            {
                // The enterprise value is computable and is served; what cannot be claimed is the share price, so the row
                // carries the absence and no per-share figure rather than a firm value dressed as one.
                return new PeerMultipleValue(
                    scenario.Kind,
                    scenario.Probability,
                    measure,
                    Round(metric),
                    Round(applied),
                    analystMultiple,
                    deviation,
                    Round(value),
                    null,
                    label,
                    "The enterprise value cannot cross to equity: the latest recorded period does not carry both total debt and cash and equivalents, and a bridge of zero would be a claim the record cannot support.");
            }

            equity = value - usable.NetDebt!.Value;
        }

        return new PeerMultipleValue(
            scenario.Kind,
            scenario.Probability,
            measure,
            Round(metric),
            Round(applied),
            analystMultiple,
            deviation,
            Round(value),
            Round(equity!.Value / shares.Value),
            label,
            null);
    }

    private static PeerMultipleValue Missing(
        ValuationScenarioParameters scenario,
        string measure,
        string label,
        string absence) =>
        new(
            scenario.Kind,
            scenario.Probability,
            measure,
            null,
            null,
            null,
            null,
            null,
            null,
            label,
            absence);

    private static string Basis(ValuationMethodInputs inputs, PeerMultipleSet cohort)
    {
        var medians = cohort.Medians
            .Select(median => median.IsAssessable && median.Median is { } value
                ? string.Create(CultureInfo.InvariantCulture, $"{median.Measure} {value:0.####} over {median.Count} peer(s)")
                : string.Create(CultureInfo.InvariantCulture, $"{median.Measure} not available"))
            .ToArray();

        var authored = inputs.Scenarios
            .OrderBy(scenario => scenario.Kind)
            .Select(scenario => string.Create(
                CultureInfo.InvariantCulture,
                $"{scenario.Kind} {scenario.PeerMultiple:0.####}"))
            .ToArray();

        return string.Format(
            CultureInfo.InvariantCulture,
            "The cohort: {0} The medians applied: {1}. The analyst's authored price multiples: {2} (served beside the median, not applied).",
            cohort.Basis,
            medians.Length == 0 ? "none" : string.Join("; ", medians),
            authored.Length == 0 ? "none" : string.Join(", ", authored));
    }

    private static decimal? Round(decimal? value) =>
        value is { } number ? Math.Round(number, ValueDecimalPlaces, MidpointRounding.AwayFromZero) : null;

    private static decimal Round(decimal value) =>
        Math.Round(value, ValueDecimalPlaces, MidpointRounding.AwayFromZero);
}


