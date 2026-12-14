using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One method's contribution to one scenario of the spectrum (<c>WAVE-4.5</c>, <c>WI-0248</c>, <c>DEC-184</c>): the method,
/// the label that says what it measured, the authored weight it carries, and its per-share value or the reason there is none.
/// </summary>
/// <remarks>
/// <b>A zero weight is a stated exclusion, not an absence.</b> The liquidation floor travels in the same table as the methods
/// the composite weights, with a weight of zero, so a reader can see that it was measured and deliberately left out rather
/// than wonder whether it was forgotten (<c>DEC-184</c> point 3).
/// </remarks>
/// <param name="Method">The method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="Label">What the value measured, in the method's own words — such as <c>P/E (trailing twelve months)</c>.</param>
/// <param name="Weight">The authored weight the method carries in the composite; the floor carries zero.</param>
/// <param name="PerShareValue">The per-share value, or <c>null</c> when the method has none in this scenario.</param>
/// <param name="Absence">Why the method has no value, or <c>null</c> when it has one.</param>
public sealed record ValuationMethodReading(
    string Method,
    string Label,
    decimal Weight,
    decimal? PerShareValue,
    string? Absence)
{
    /// <summary>Whether the method produced a value in this scenario.</summary>
    public bool IsAssessable => Absence is null;

    /// <summary>
    /// Whether this reading enters the scenario's composite: it produced a value <b>and</b> carries a weight.
    /// </summary>
    public bool CountsInComposite => Weight > 0m && Absence is null;
}

/// <summary>
/// One scenario of the spectrum (<c>WAVE-4.5</c>, <c>WI-0248</c>, PIQ 09 §4): every method's value or absence, the weighted
/// composite over the methods that produced one, and the count and weighted share that say how much of the analyst's stated
/// view the composite actually used.
/// </summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Probability">The authored probability of the case.</param>
/// <param name="Methods">One reading per method, in the specification's method order, with the floor last.</param>
/// <param name="Composite">The weighted mean over the methods used, or <c>null</c> when no weighted method produced a value.</param>
/// <param name="MethodCount">How many methods the composite used.</param>
/// <param name="WeightedShare">
/// The authored weight the composite used: <c>Σ wₘ</c> over the methods used. One only when every weighted method produced a
/// value; below one it says the composite is a partial view rather than the whole opinion.
/// </param>
/// <param name="Absence">Why the scenario has no composite, or <c>null</c> when it has one.</param>
public sealed record ValuationSpectrumScenario(
    ValuationScenarioKind Kind,
    decimal Probability,
    IReadOnlyList<ValuationMethodReading> Methods,
    decimal? Composite,
    int MethodCount,
    decimal WeightedShare,
    string? Absence)
{
    /// <summary>Whether the scenario produced a composite.</summary>
    public bool IsAssessable => Composite is not null;
}

/// <summary>
/// The aggregate measures over the scenarios (<c>WAVE-4.5</c>, <c>WI-0248</c>): the probability-weighted value, the dispersion
/// about it, the range, and the disagreement between the methods in the base case.
/// </summary>
/// <param name="WeightedValue">The probability-weighted value over the scenarios that produced a composite, or <c>null</c>.</param>
/// <param name="ScenarioCount">How many scenarios the weighted value used.</param>
/// <param name="ProbabilityMass">The authored probability the weighted value used; one when every scenario is assessable.</param>
/// <param name="Dispersion">
/// The weighted standard deviation of the scenario composites about the weighted value, or <c>null</c> when no scenario is
/// assessable. Zero with a single scenario: one number has no spread about itself.
/// </param>
/// <param name="RangeLow">The lowest scenario composite, or <c>null</c>.</param>
/// <param name="RangeHigh">The highest scenario composite, or <c>null</c>.</param>
/// <param name="BaseComposite">The base case's composite, or <c>null</c> when the base case has none.</param>
/// <param name="Disagreement">The spread between the methods used in the base case, or <c>null</c> when it has none.</param>
/// <param name="DisagreementPercent">That spread as a percentage of the base composite, or <c>null</c>.</param>
/// <param name="DisagreementMethodCount">How many methods the disagreement was measured over.</param>
public sealed record ValuationSpectrumAggregates(
    decimal? WeightedValue,
    int ScenarioCount,
    decimal ProbabilityMass,
    decimal? Dispersion,
    decimal? RangeLow,
    decimal? RangeHigh,
    decimal? BaseComposite,
    decimal? Disagreement,
    decimal? DisagreementPercent,
    int DisagreementMethodCount);

/// <summary>
/// PIQ 09 §4's spectrum for one opportunity (<c>WAVE-4.5</c>, <c>WI-0248</c>, <c>DEC-184</c>): the four methods per scenario,
/// the weighted composite, the probability-weighted value, the dispersion, the range and the base-case disagreement — with the
/// liquidation floor beside the spectrum and outside the arithmetic.
/// </summary>
/// <param name="Scenarios">One row per authored scenario, in <see cref="ValuationScenarioKind"/> order.</param>
/// <param name="WeightedValue">The probability-weighted value, or <c>null</c> when no scenario produced a composite.</param>
/// <param name="ScenarioCount">How many scenarios the weighted value used.</param>
/// <param name="ProbabilityMass">The authored probability the weighted value used.</param>
/// <param name="Dispersion">The weighted standard deviation about the weighted value, or <c>null</c>.</param>
/// <param name="RangeLow">The lowest scenario composite, or <c>null</c>.</param>
/// <param name="RangeHigh">The highest scenario composite, or <c>null</c>.</param>
/// <param name="BaseComposite">The base case's composite, or <c>null</c>.</param>
/// <param name="Disagreement">The spread between the base case's methods, or <c>null</c>.</param>
/// <param name="DisagreementPercent">That spread as a percentage of the base composite, or <c>null</c>.</param>
/// <param name="DisagreementMethodCount">How many methods the disagreement was measured over.</param>
/// <param name="Floor">The liquidation floor, beside the spectrum and never weighted, or <c>null</c> when the inputs were refused.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the inputs the arithmetic read; never of the clock (<c>DEC-039</c>).</param>
/// <param name="Basis">The set version, the weights and the cohort the numbers came from.</param>
/// <param name="Note">What a spectrum is, and what it is not.</param>
/// <param name="Refusal">
/// Why the spectrum was refused before any arithmetic — a weight set or a probability set that does not sum to one — or
/// <c>null</c> when it was computed.
/// </param>
public sealed record ValuationSpectrumModel(
    IReadOnlyList<ValuationSpectrumScenario> Scenarios,
    decimal? WeightedValue,
    int ScenarioCount,
    decimal ProbabilityMass,
    decimal? Dispersion,
    decimal? RangeLow,
    decimal? RangeHigh,
    decimal? BaseComposite,
    decimal? Disagreement,
    decimal? DisagreementPercent,
    int DisagreementMethodCount,
    AssetFloorModel? Floor,
    string EvidenceFingerprint,
    string Basis,
    string Note,
    string? Refusal)
{
    /// <summary>Whether a probability-weighted value was produced.</summary>
    public bool IsAssessable => WeightedValue is not null;
}

/// <summary>
/// PIQ 09 §4's spectrum and probability-weighted composite as arithmetic over the analyst's own numbers (<c>WAVE-4.5</c>,
/// <c>WI-0248</c>, <c>DEC-184</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>The arithmetic combines; it does not choose.</b> Every rate, probability, weight and multiple is the author's
/// (<c>DEC-181</c>), the cohort's medians are the cohort read's (<c>DEC-183</c>), and the only numbers this type introduces are
/// the ones that follow from combining them: a weighted mean, a weighted standard deviation, a range and a spread. It writes
/// nothing, calls nothing and reads no clock.
/// </para>
/// <para>
/// <b>The composite is a mean over the methods that produced a value in that scenario.</b> A method that is absent removes its
/// weight instead of contributing a zero, which is why the count and the weighted share travel with every composite: a
/// two-method composite at 0.6 of the weights must not read as the whole opinion.
/// </para>
/// <para>
/// <b>The floor is measured and not weighted.</b> It appears in every scenario's readings with a weight of zero: a liquidation
/// floor averaged with going-concern values would be a fourth opinion pretending to be a fourth measurement (PIQ 09 §3.4).
/// </para>
/// <para>
/// <b>A malformed contract is refused, not averaged.</b> The authored weights and probabilities must each sum to one within
/// <see cref="SumTolerance"/>; the authoring rules already refuse anything else (<c>DEC-179</c>), but a set recorded before a
/// rule changed still exists, and a spectrum computed from it would be arithmetic over a contract nobody signed.
/// </para>
/// <para>
/// <b>The document's exemplar is not the acceptance test.</b> PIQ 09 §9.1 records that the exemplar's composite row does not
/// reconcile with its method rows; this calculator is checked by reproducibility against hand-computed examples instead.
/// </para>
/// </remarks>
public static class ValuationSpectrumCalculator
{
    /// <summary>Decimal places a served money value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>Decimal places a served percentage carries.</summary>
    public const int PercentDecimalPlaces = 4;

    /// <summary>Tolerance inside which probabilities and method weights count as summing to one.</summary>
    /// <remarks>
    /// <see cref="ValuationAssumptionRules.SumTolerance"/> and not a second number: two "sums to one" rules that differ by a
    /// hair would accept a set in one place and refuse it in another.
    /// </remarks>
    public const decimal SumTolerance = ValuationAssumptionRules.SumTolerance;

    /// <summary>The weight the liquidation floor carries: none, because it is not a going-concern value.</summary>
    public const decimal FloorWeight = 0m;

    /// <summary>The label the discounted cash flow's reading carries.</summary>
    public const string DiscountedCashFlowLabel = "Discounted cash flow (projected free cash flow, per share)";

    /// <summary>The label the dividend discount model's reading carries.</summary>
    public const string DividendDiscountLabel = "Dividend discount (Gordon growth, per share)";

    /// <summary>What the spectrum is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A spectrum is arithmetic over the analyst's own numbers: each scenario's composite is a weighted mean over the methods " +
        "that produced a value there, and the weighted value is those composites combined by the authored probabilities. It " +
        "moves no score, records no expectation and recommends nothing.";

    /// <summary>The stated exclusion of the floor, so no reader has to infer it from a missing column.</summary>
    public const string FloorNote =
        "The liquidation floor travels beside the spectrum and carries no weight: averaging a floor with going-concern values " +
        "would be a fourth opinion pretending to be a fourth measurement.";

    /// <summary>
    /// Computes the spectrum for every authored scenario, with the weighted value, the dispersion, the range and the base-case
    /// disagreement.
    /// </summary>
    /// <param name="inputs">The record's aggregates and the authored set.</param>
    /// <param name="cohort">The medians the multiples are applied at.</param>
    /// <returns>The spectrum, or the refusal that stopped it before any arithmetic.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static ValuationSpectrumModel Compute(ValuationMethodInputs inputs, PeerMultipleSet cohort)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(cohort);

        var refusal = Refusal(inputs);

        if (refusal is not null)
        {
            return Refused(inputs, refusal);
        }

        var discountedCashFlow = DiscountedCashFlowCalculator.Compute(inputs);
        var multiples = PeerMultiplesCalculator.Compute(inputs, cohort);
        var dividend = DividendDiscountCalculator.Compute(inputs);
        var floor = AssetFloorCalculator.Compute(inputs);

        var scenarios = inputs.Scenarios
            .OrderBy(scenario => scenario.Kind)
            .Select(scenario => Compose(
                scenario.Kind,
                scenario.Probability,
                Readings(inputs, multiples, discountedCashFlow, dividend, floor, scenario.Kind)))
            .ToArray();

        var aggregates = Aggregate(scenarios);

        return new ValuationSpectrumModel(
            scenarios,
            aggregates.WeightedValue,
            aggregates.ScenarioCount,
            aggregates.ProbabilityMass,
            aggregates.Dispersion,
            aggregates.RangeLow,
            aggregates.RangeHigh,
            aggregates.BaseComposite,
            aggregates.Disagreement,
            aggregates.DisagreementPercent,
            aggregates.DisagreementMethodCount,
            floor,
            Fingerprint(inputs, cohort, floor),
            Basis(inputs, cohort, aggregates),
            $"{MethodNote} {FloorNote}",
            null);
    }

    /// <summary>
    /// Composes one scenario: the weighted mean over the methods that produced a value, its count, and the weighted share it
    /// used.
    /// </summary>
    /// <param name="kind">Which authored case this is.</param>
    /// <param name="probability">The authored probability of the case.</param>
    /// <param name="methods">The methods' readings, in method order.</param>
    /// <returns>The scenario, with its composite or the reason it has none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="methods"/> is null.</exception>
    public static ValuationSpectrumScenario Compose(
        ValuationScenarioKind kind,
        decimal probability,
        IReadOnlyList<ValuationMethodReading> methods)
    {
        ArgumentNullException.ThrowIfNull(methods);

        var used = methods.Where(method => method.CountsInComposite).ToArray();
        var share = used.Sum(method => method.Weight);

        if (used.Length == 0 || share <= 0m)
        {
            var stated = methods
                .Where(method => method.Weight > 0m)
                .Select(method => $"{method.Method} ({method.Absence ?? "no value"})")
                .ToArray();

            var absence = stated.Length == 0
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"No method in the {kind} scenario carries a weight, so the scenario composite is not a number the set states.")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"No weighted method produced a value in the {kind} scenario, so it has no composite: a mean over nothing is not zero, it is absent. The methods that carry a weight: {string.Join("; ", stated)}.");

            return new ValuationSpectrumScenario(kind, probability, methods, null, 0, 0m, absence);
        }

        var composite = used.Sum(method => method.Weight * method.PerShareValue!.Value) / share;

        return new ValuationSpectrumScenario(
            kind,
            probability,
            methods,
            Round(composite, ValueDecimalPlaces),
            used.Length,
            Round(share, ValueDecimalPlaces),
            null);
    }

    /// <summary>
    /// Aggregates the scenarios: the weighted value over the assessable ones, the weighted standard deviation about it, the
    /// range, and the spread between the base case's methods.
    /// </summary>
    /// <param name="scenarios">The composed scenarios.</param>
    /// <returns>The aggregate measures, each <c>null</c> when the scenarios cannot support it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="scenarios"/> is null.</exception>
    public static ValuationSpectrumAggregates Aggregate(IReadOnlyList<ValuationSpectrumScenario> scenarios)
    {
        ArgumentNullException.ThrowIfNull(scenarios);

        var assessed = scenarios
            .Where(scenario => scenario.Composite is not null)
            .ToArray();

        if (assessed.Length == 0)
        {
            return new(null, 0, 0m, null, null, null, null, null, null, 0);
        }

        var mass = assessed.Sum(scenario => scenario.Probability);
        var weight = assessed.Sum(scenario => scenario.Composite!.Value * scenario.Probability);

        // A probability mass of zero cannot weight anything: the composites are still served, but the value they combine to is
        // absent rather than a division by nothing.
        var weightedValue = mass > 0m ? Round(weight / mass, ValueDecimalPlaces) : (decimal?)null;

        var dispersion = weightedValue is { } mean && mass > 0m
            ? Round(
                (decimal)Math.Sqrt((double)(assessed.Sum(scenario =>
                    scenario.Probability * (scenario.Composite!.Value - mean) * (scenario.Composite!.Value - mean)) / mass)),
                ValueDecimalPlaces)
            : (decimal?)null;

        var composites = assessed.Select(scenario => scenario.Composite!.Value).ToArray();
        var baseScenario = assessed.FirstOrDefault(scenario => scenario.Kind == ValuationScenarioKind.Base);

        var baseMethods = baseScenario?.Methods
            .Where(method => method.CountsInComposite)
            .Select(method => method.PerShareValue!.Value)
            .ToArray() ?? [];

        decimal? disagreement = baseMethods.Length == 0 ? null : Round(baseMethods.Max() - baseMethods.Min(), ValueDecimalPlaces);

        decimal? disagreementPercent = disagreement is { } spread && baseScenario?.Composite is { } baseComposite && baseComposite != 0m
            ? Round(spread / baseComposite * 100m, PercentDecimalPlaces)
            : (decimal?)null;

        return new ValuationSpectrumAggregates(
            weightedValue,
            assessed.Length,
            Round(mass, ValueDecimalPlaces),
            dispersion,
            composites.Min(),
            composites.Max(),
            baseScenario?.Composite,
            disagreement,
            disagreementPercent,
            baseMethods.Length);
    }

    /// <summary>
    /// Why the inputs cannot produce a spectrum, or <c>null</c> when they can: the authored method weights and the authored
    /// probabilities must each sum to one within <see cref="SumTolerance"/>.
    /// </summary>
    /// <param name="inputs">The inputs to inspect.</param>
    /// <returns>The one sentence that refuses the inputs, or <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">The inputs are null.</exception>
    public static string? Refusal(ValuationMethodInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var weights = inputs.PeerMultipleWeight + inputs.DiscountedCashFlowWeight + inputs.DividendDiscountWeight;

        if (Math.Abs(weights - 1m) > SumTolerance)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The authored method weights sum to {weights:0.####} rather than 1, so the composite would divide by a share nobody stated. The set that carries them is refused before any arithmetic is done with it.");
        }

        var probabilities = inputs.Scenarios.Sum(scenario => scenario.Probability);

        if (inputs.Scenarios.Count == 0 || Math.Abs(probabilities - 1m) > SumTolerance)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The authored probabilities sum to {probabilities:0.####} rather than 1, so the weighted value would not be a weighted mean of the scenarios the analyst stated.");
        }

        return null;
    }

    private static ValuationSpectrumModel Refused(ValuationMethodInputs inputs, string refusal) =>
        new(
            [],
            null,
            0,
            0m,
            null,
            null,
            null,
            null,
            null,
            null,
            0,
            null,
            Digest(string.Create(CultureInfo.InvariantCulture, $"spectrum-refused|{inputs.AssumptionSetFingerprint}|{refusal}")),
            inputs.Basis,
            $"{MethodNote} {FloorNote} No arithmetic was performed: {refusal}",
            refusal);

    private static IReadOnlyList<ValuationMethodReading> Readings(
        ValuationMethodInputs inputs,
        PeerMultiplesModel multiples,
        DiscountedCashFlowModel discountedCashFlow,
        DividendDiscountModel dividend,
        AssetFloorModel floor,
        ValuationScenarioKind kind)
    {
        var cashFlow = discountedCashFlow.Scenarios.FirstOrDefault(scenario => scenario.Kind == kind);
        var gordon = dividend.Scenarios.FirstOrDefault(scenario => scenario.Kind == kind);

        return
        [
            PeerReading(multiples, kind, inputs.PeerMultipleWeight),
            new(
                ValuationMethods.DiscountedCashFlow,
                DiscountedCashFlowLabel,
                inputs.DiscountedCashFlowWeight,
                cashFlow?.PerShareValue,
                cashFlow?.Absence),
            new(
                ValuationMethods.DividendDiscount,
                DividendDiscountLabel,
                inputs.DividendDiscountWeight,
                gordon?.PerShareValue,
                gordon?.Absence),
            new(
                ValuationMethods.AssetBased,
                floor.Label,
                FloorWeight,
                floor.PerShareValue,
                floor.Absence),
        ];
    }

    /// <summary>
    /// The multiples' single reading for one scenario: the first price measure that produced a share value, in the order
    /// P/E, P/S, EV/EBITDA — the first two are equity values already and the third crosses to equity through the bridge
    /// <c>DEC-183</c> names.
    /// </summary>
    private static ValuationMethodReading PeerReading(
        PeerMultiplesModel multiples,
        ValuationScenarioKind kind,
        decimal weight)
    {
        var rows = multiples.Values.Where(row => row.Kind == kind).ToArray();

        var chosen = PeerMeasures.Tracked
            .Select(measure => rows.FirstOrDefault(row => string.Equals(row.Measure, measure, StringComparison.Ordinal)))
            .FirstOrDefault(row => row is { IsAssessable: true, PerShareValue: not null });

        if (chosen is not null)
        {
            return new(ValuationMethods.PeerMultiples, chosen.Label, weight, chosen.PerShareValue, null);
        }

        var reasons = rows
            .Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Measure}: {row.Absence}"))
            .ToArray();

        return new(
            ValuationMethods.PeerMultiples,
            $"{PeerMeasures.PriceToEarnings} ({PeerMultiplesCalculator.Window})",
            weight,
            null,
            reasons.Length == 0
                ? "The cohort holds no measure for this scenario, so the multiples method has nothing to apply."
                : $"No price measure produced a share value in the {kind} scenario, so the multiples method is absent. {string.Join(" ", reasons)}");
    }

    private static string Basis(
        ValuationMethodInputs inputs,
        PeerMultipleSet cohort,
        ValuationSpectrumAggregates aggregates) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "The analyst's authored set version {0} (fingerprint {1}…): peer multiples {2:0.####}, discounted cash flow {3:0.####}, " +
            "dividend discount {4:0.####} — the liquidation floor carries no weight. {5} of {6} authored scenario(s) produced a " +
            "composite over {7:0.####} of the authored probability. {8}",
            inputs.AssumptionSetVersion,
            inputs.AssumptionSetFingerprint.Length > 12 ? inputs.AssumptionSetFingerprint[..12] : inputs.AssumptionSetFingerprint,
            inputs.PeerMultipleWeight,
            inputs.DiscountedCashFlowWeight,
            inputs.DividendDiscountWeight,
            aggregates.ScenarioCount,
            inputs.Scenarios.Count,
            aggregates.ProbabilityMass,
            cohort.Basis);

    /// <summary>
    /// Digest of exactly the inputs the arithmetic read: the assumption set (fingerprint and version), the recorded aggregates
    /// that entered, and the cohort's medians with their measures and counts. The last recorded close is deliberately outside
    /// it — it enters no method's arithmetic, and a fingerprint that moves with every session is not evidence.
    /// </summary>
    private static string Fingerprint(ValuationMethodInputs inputs, PeerMultipleSet cohort, AssetFloorModel floor)
    {
        var aggregates = inputs.Aggregates;
        var stocks = aggregates.Stocks;
        var builder = new StringBuilder();

        builder.Append(CultureInfo.InvariantCulture,
            $"spectrum-v1|set={inputs.AssumptionSetFingerprint}|v={inputs.AssumptionSetVersion}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"rev={Number(aggregates.Revenue)}|ni={Number(aggregates.NetIncome)}|eps={Number(aggregates.Eps)}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"fcf={Number(aggregates.FreeCashFlow)}|oi={Number(aggregates.OperatingIncome)}|da={Number(aggregates.DepreciationAndAmortization)}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"dps={Number(aggregates.DividendsPerShare)}|shares={Number(aggregates.SharesOutstanding)}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"assets={Number(stocks?.TotalAssets)}|liab={Number(stocks?.TotalLiabilities)}|debt={Number(stocks?.TotalDebt)}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"cash={Number(stocks?.CashAndEquivalents)}|asof={stocks?.AsOf:yyyy-MM-dd}|floor={Number(floor.PerShareValue)}|");

        foreach (var median in cohort.Medians.OrderBy(median => median.Measure, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"m:{median.Measure}={Number(median.Median)}/{median.Count};");
        }

        return Digest(builder.ToString());
    }

    private static string Number(decimal? value) =>
        value is { } number ? number.ToString("0.############################", CultureInfo.InvariantCulture) : "-";

    private static string Digest(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static decimal Round(decimal value, int decimalPlaces) =>
        Math.Round(value, decimalPlaces, MidpointRounding.AwayFromZero);
}
