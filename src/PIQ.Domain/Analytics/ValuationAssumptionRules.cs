using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One authored scenario as a caller submits it (<c>WAVE-4.3</c>): every value nullable, because "the analyst did not
/// state it" has to be distinguishable from "the analyst stated zero" (<c>DEC-042</c>, <c>DEC-179</c>).
/// </summary>
/// <param name="Kind"><c>Bear</c>, <c>Base</c> or <c>Bull</c>, case-insensitively.</param>
/// <param name="Probability">Probability of the scenario, in <c>(0, 1]</c>.</param>
/// <param name="GrowthRate">Growth rate the discounted cash flow projects.</param>
/// <param name="DiscountRate">Discount rate, strictly above the set's terminal growth rate.</param>
/// <param name="PeerMultiple">Peer multiple the multiples method applies.</param>
/// <param name="DividendGrowthRate">Dividend growth rate the dividend discount model compounds by.</param>
public sealed record ValuationAssumptionScenarioDraft(
    string? Kind,
    decimal? Probability,
    decimal? GrowthRate,
    decimal? DiscountRate,
    decimal? PeerMultiple,
    decimal? DividendGrowthRate);

/// <summary>
/// One authored peer reference as a caller submits it (<c>WAVE-4.3</c>, <c>WI-0261</c>).
/// </summary>
/// <param name="Symbol">The peer's ticker symbol.</param>
/// <param name="Metric"><c>P/E</c> or <c>P/FFO</c>, case-insensitively.</param>
/// <param name="Multiple">The multiple as authored.</param>
/// <param name="Source">Where it was read from.</param>
/// <param name="AsOf">The date it describes.</param>
/// <param name="Caveat">The caveat the comparison needs.</param>
public sealed record ValuationAssumptionPeerDraft(
    string? Symbol,
    string? Metric,
    decimal? Multiple,
    string? Source,
    DateTime? AsOf,
    string? Caveat);

/// <summary>
/// One authored assumption set as a caller submits it (<c>WAVE-4.3</c>, <c>WI-0243</c>). This is both the request body and
/// the input to <see cref="ValuationAssumptionRules"/>, so the API, the service and the tests cannot disagree about the
/// shape of a submission.
/// </summary>
/// <param name="HorizonYears">Explicit projection horizon, 1–15 years.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate as a fraction.</param>
/// <param name="MarginOfSafety">Margin of safety as a fraction, strictly between 0 and 1 (<c>DEC-185</c> point 7).</param>
/// <param name="PreferredEquity">Preferred equity the asset floor deducts; zero is a stated zero.</param>
/// <param name="Intangibles">Intangibles the asset floor deducts; zero is a stated zero.</param>
/// <param name="PeerMultipleWeight">Weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">The three authored scenarios.</param>
/// <param name="Peers">The authored peer references; empty when the tracked cohort is the cohort.</param>
/// <param name="Reason">Why the version exists, in the author's words. Required on every version, the first included.</param>
public sealed record ValuationAssumptionDraft(
    int? HorizonYears,
    decimal? TerminalGrowthRate,
    decimal? MarginOfSafety,
    decimal? PreferredEquity,
    decimal? Intangibles,
    decimal? PeerMultipleWeight,
    decimal? DiscountedCashFlowWeight,
    decimal? DividendDiscountWeight,
    IReadOnlyList<ValuationAssumptionScenarioDraft>? Scenarios,
    IReadOnlyList<ValuationAssumptionPeerDraft>? Peers,
    string? Reason);

/// <summary>Why one part of a submission was refused, and which part it was (<c>WAVE-4.3</c>).</summary>
/// <param name="Parameter">The parameter's path, such as <c>scenarios[Base].discountRate</c>.</param>
/// <param name="Reason">What is wrong with it, in the platform's words.</param>
public sealed record ValuationAssumptionRefusal(string Parameter, string Reason);

/// <summary>One accepted scenario, with every value parsed (<c>WAVE-4.3</c>).</summary>
/// <param name="Kind">Which case this is.</param>
/// <param name="Probability">Probability, in <c>(0, 1]</c>.</param>
/// <param name="GrowthRate">Authored growth rate.</param>
/// <param name="DiscountRate">Authored discount rate.</param>
/// <param name="PeerMultiple">Authored peer multiple.</param>
/// <param name="DividendGrowthRate">Authored dividend growth rate.</param>
public sealed record ValuationAssumptionScenarioValue(
    ValuationScenarioKind Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal PeerMultiple,
    decimal DividendGrowthRate);

/// <summary>One accepted peer reference (<c>WAVE-4.3</c>, <c>WI-0261</c>).</summary>
/// <param name="Symbol">The peer's symbol.</param>
/// <param name="Metric">The metric, normalised to <c>P/E</c> or <c>P/FFO</c>.</param>
/// <param name="Multiple">The multiple.</param>
/// <param name="Source">Where it was read from.</param>
/// <param name="AsOf">The date it describes.</param>
/// <param name="Caveat">The caveat, verbatim.</param>
public sealed record ValuationAssumptionPeerValue(
    string Symbol,
    string Metric,
    decimal Multiple,
    string Source,
    DateTime AsOf,
    string? Caveat);

/// <summary>
/// A validated submission (<c>WAVE-4.3</c>): the refusals it earned, and — when it earned none — the parsed values and the
/// content fingerprint. Both are always present, so a caller never has to ask twice why something was refused.
/// </summary>
/// <param name="Refusals">Every reason the submission cannot be recorded, in the rules' fixed order.</param>
/// <param name="Values">The accepted values, or <c>null</c> when anything was refused.</param>
public sealed record ValuationAssumptionValidation(
    IReadOnlyList<ValuationAssumptionRefusal> Refusals,
    ValuationAssumptionValues? Values)
{
    /// <summary>Whether the submission can be recorded.</summary>
    public bool IsAccepted => Values is not null;

    /// <summary>The single reason a caller is answered with when the submission is refused, or <c>null</c>.</summary>
    public string? Problem => Refusals.Count == 0 ? null : Refusals[0].Reason;
}

/// <summary>The accepted content of one version, with the fingerprint that names it (<c>WAVE-4.3</c>).</summary>
/// <param name="HorizonYears">Projection horizon in years.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate.</param>
/// <param name="MarginOfSafety">Margin of safety.</param>
/// <param name="PreferredEquity">Authored preferred equity.</param>
/// <param name="Intangibles">Authored intangibles.</param>
/// <param name="PeerMultipleWeight">Weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">The three scenarios, in <see cref="ValuationScenarioKind"/> order.</param>
/// <param name="Peers">The peer references, by symbol and metric.</param>
/// <param name="Fingerprint">Digest of the content, without a clock, a locale or a version number.</param>
public sealed record ValuationAssumptionValues(
    int HorizonYears,
    decimal TerminalGrowthRate,
    decimal MarginOfSafety,
    decimal PreferredEquity,
    decimal Intangibles,
    decimal PeerMultipleWeight,
    decimal DiscountedCashFlowWeight,
    decimal DividendDiscountWeight,
    IReadOnlyList<ValuationAssumptionScenarioValue> Scenarios,
    IReadOnlyList<ValuationAssumptionPeerValue> Peers,
    string Fingerprint)
{
    /// <summary>The scenario of one kind.</summary>
    /// <param name="kind">Which kind to read.</param>
    /// <returns>The scenario, or <c>null</c> when the set does not state it (it always does once accepted).</returns>
    public ValuationAssumptionScenarioValue? Scenario(ValuationScenarioKind kind) =>
        Scenarios.FirstOrDefault(scenario => scenario.Kind == kind);
}

/// <summary>
/// The rules an authored assumption set has to satisfy before it is recorded (<c>WAVE-4.3</c>, <c>WI-0243</c>,
/// <c>DEC-179</c>). A pure function of the submission, so the API, the service and the tests cannot disagree about what a
/// valid set is.
/// </summary>
/// <remarks>
/// <para>
/// <b>No defaults and no inference.</b> Every parameter is required, and a blank one is refused <em>naming the
/// parameter</em> rather than defaulted to zero (<c>D6</c>). Zero is still authorable — the design record's own §3.5 says so
/// for preferred equity and intangibles — because a stated zero and an absent value are different claims.
/// </para>
/// <para>
/// <b>Refusals come in a fixed order</b> so the same submission is always answered the same way: the scenario set first,
/// then blanks, then the horizon, the probabilities, their sum, the discount-to-terminal-growth relation, the method
/// weights and their sum, the margin, and the peer references last. The order matters to a reader: "you stated no Bull
/// scenario" is a more useful first sentence than "your probabilities do not sum to one".
/// </para>
/// <para>
/// <b>The weights are the analyst's, and the asset floor is not weighted.</b> The sample workbook weights peer, DCF and
/// DDM (<c>0.4/0.4/0.2</c>, and <c>0.7/0/0.3</c> for PSA); the asset-based floor is a liquidation floor reported beside the
/// composite, never averaged into it.
/// </para>
/// </remarks>
public static class ValuationAssumptionRules
{
    /// <summary>Tolerance inside which probabilities and method weights count as summing to one.</summary>
    /// <remarks>
    /// The same number <see cref="MoifWeightSet.SumTolerance"/> uses, deliberately: two "sums to one" rules that differ by a
    /// hair would validate a set in one place and refuse it in another.
    /// </remarks>
    public const decimal SumTolerance = MoifWeightSet.SumTolerance;

    /// <summary>Shortest projection horizon the document's discounted cash flow is defined over.</summary>
    public const int MinimumHorizonYears = 1;

    /// <summary>Longest projection horizon the document states.</summary>
    public const int MaximumHorizonYears = 15;

    /// <summary>
    /// The metrics a peer reference may carry: a price multiple, a price-to-funds-from-operations, and the enterprise-value
    /// multiple <c>DEC-183</c> admits so that EV/EBITDA has a cohort of its own kind.
    /// </summary>
    public static IReadOnlyList<string> PeerMetrics { get; } =
    [
        PeerMeasures.PriceToEarnings,
        PeerMeasures.PriceToFundsFromOperations,
        PeerMeasures.EnterpriseValueToEbitda,
    ];

    /// <summary>Longest peer symbol accepted, matching the column.</summary>
    public const int MaximumSymbolLength = 32;

    /// <summary>Longest peer source accepted, matching the column.</summary>
    public const int MaximumSourceLength = 256;

    /// <summary>Longest peer caveat accepted, matching the column.</summary>
    public const int MaximumCaveatLength = 512;

    /// <summary>Longest reason accepted for a version, matching the column.</summary>
    public const int MaximumReasonLength = 256;

    private const string RateFormat = "0.000000";

    /// <summary>
    /// Validates one submission and parses it, or states every reason it cannot be recorded.
    /// </summary>
    /// <param name="draft">The submission, or <c>null</c> when the body was empty.</param>
    /// <returns>The refusals and, when there are none, the accepted values and their fingerprint.</returns>
    public static ValuationAssumptionValidation Validate(ValuationAssumptionDraft? draft)
    {
        var refusals = new List<ValuationAssumptionRefusal>();

        if (draft is null)
        {
            refusals.Add(new("assumptions", "No assumption set was submitted."));
            return new(refusals, null);
        }

        var reason = draft.Reason?.Trim() ?? string.Empty;

        if (reason.Length == 0)
        {
            refusals.Add(new("reason",
                "Every version records why it exists: a replacement is an opinion someone will be asked about, and an unstated reason cannot be audited."));
        }
        else if (reason.Length > MaximumReasonLength)
        {
            refusals.Add(new("reason", $"A version's reason may be at most {MaximumReasonLength} characters."));
        }

        var scenarios = ValidateScenarios(draft.Scenarios, refusals);

        Required(draft.TerminalGrowthRate, "terminalGrowthRate",
            "A set must state its terminal growth rate: the platform never assumes one.", refusals);
        Required(draft.MarginOfSafety, "marginOfSafety",
            "A set must state its margin of safety: the maximum price multiplies the composite by it.", refusals);
        Required(draft.PreferredEquity, "preferredEquity",
            "A set must state its preferred equity, even if the answer is zero: an absent term and a stated zero are different claims.", refusals);
        Required(draft.Intangibles, "intangibles",
            "A set must state its intangibles, even if the answer is zero: an absent term and a stated zero are different claims.", refusals);
        Required(draft.PeerMultipleWeight, "methodWeights.peerMultiple",
            "A set must state the weight the peer-multiples method carries.", refusals);
        Required(draft.DiscountedCashFlowWeight, "methodWeights.discountedCashFlow",
            "A set must state the weight the discounted-cash-flow method carries.", refusals);
        Required(draft.DividendDiscountWeight, "methodWeights.dividendDiscount",
            "A set must state the weight the dividend-discount method carries.", refusals);

        if (draft.HorizonYears is not { } horizon)
        {
            refusals.Add(new("horizonYears",
                "A set must state its projection horizon in years: the platform never assumes one."));
        }
        else if (horizon < MinimumHorizonYears)
        {
            refusals.Add(new("horizonYears", string.Create(
                CultureInfo.InvariantCulture,
                $"A projection horizon must be at least {MinimumHorizonYears} year; {horizon} gives the discounted cash flow nothing to project.")));
        }
        else if (horizon > MaximumHorizonYears)
        {
            refusals.Add(new("horizonYears", string.Create(
                CultureInfo.InvariantCulture,
                $"A projection horizon may be at most {MaximumHorizonYears} years; {horizon} is beyond the band PIQ 09 §3.2 states.")));
        }

        if (scenarios.Count == 3)
        {
            CheckProbabilities(scenarios, refusals);

            if (draft.TerminalGrowthRate is { } terminalGrowth)
            {
                CheckDiscountRates(scenarios, terminalGrowth, refusals);
            }
        }

        var weights = CheckMethodWeights(draft, refusals);
        CheckMargin(draft.MarginOfSafety, refusals);
        var peers = CheckPeers(draft.Peers, refusals);

        if (refusals.Count > 0)
        {
            return new(refusals, null);
        }

        var values = new ValuationAssumptionValues(
            draft.HorizonYears!.Value,
            draft.TerminalGrowthRate!.Value,
            draft.MarginOfSafety!.Value,
            draft.PreferredEquity!.Value,
            draft.Intangibles!.Value,
            weights.Peer,
            weights.DiscountedCashFlow,
            weights.DividendDiscount,
            scenarios,
            peers,
            Fingerprint(
                draft.HorizonYears.Value,
                draft.TerminalGrowthRate.Value,
                draft.MarginOfSafety.Value,
                draft.PreferredEquity.Value,
                draft.Intangibles.Value,
                weights,
                scenarios,
                peers));

        return new(refusals, values);
    }

    /// <summary>
    /// The digest of one version's content: SHA-256 over the named parameters formatted invariantly, with no clock, no
    /// locale and no version number, so the same opinion twice hashes the same (<c>DEC-039</c>).
    /// </summary>
    /// <param name="horizonYears">Projection horizon.</param>
    /// <param name="terminalGrowthRate">Terminal growth rate.</param>
    /// <param name="marginOfSafety">Margin of safety.</param>
    /// <param name="preferredEquity">Preferred equity.</param>
    /// <param name="intangibles">Intangibles.</param>
    /// <param name="weights">The three method weights.</param>
    /// <param name="scenarios">The three scenarios.</param>
    /// <param name="peers">The peer references.</param>
    /// <returns>Lower-case hexadecimal SHA-256 of the canonical text.</returns>
    public static string Fingerprint(
        int horizonYears,
        decimal terminalGrowthRate,
        decimal marginOfSafety,
        decimal preferredEquity,
        decimal intangibles,
        (decimal Peer, decimal DiscountedCashFlow, decimal DividendDiscount) weights,
        IReadOnlyList<ValuationAssumptionScenarioValue> scenarios,
        IReadOnlyList<ValuationAssumptionPeerValue> peers)
    {
        ArgumentNullException.ThrowIfNull(scenarios);
        ArgumentNullException.ThrowIfNull(peers);

        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"asmt-v1|n={horizonYears}|");
        builder.Append(CultureInfo.InvariantCulture, $"gterm={Rate(terminalGrowthRate)}|mos={Rate(marginOfSafety)}|");
        builder.Append(CultureInfo.InvariantCulture, $"pref={Rate(preferredEquity)}|intang={Rate(intangibles)}|");
        builder.Append(CultureInfo.InvariantCulture,
            $"w.peer={Rate(weights.Peer)}|w.dcf={Rate(weights.DiscountedCashFlow)}|w.ddm={Rate(weights.DividendDiscount)}|");

        foreach (var scenario in scenarios.OrderBy(s => s.Kind))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{scenario.Kind}:p={Rate(scenario.Probability)},g={Rate(scenario.GrowthRate)},r={Rate(scenario.DiscountRate)},m={Rate(scenario.PeerMultiple)},dg={Rate(scenario.DividendGrowthRate)}|");
        }

        foreach (var peer in peers.OrderBy(p => p.Symbol, StringComparer.Ordinal).ThenBy(p => p.Metric, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"peer:{peer.Symbol}:{peer.Metric}:{Rate(peer.Multiple)}:{peer.Source}:{peer.AsOf:yyyy-MM-dd}:{peer.Caveat}|");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    /// <summary>Parses a scenario kind name, case-insensitively, and refuses a number or a partial match.</summary>
    /// <param name="kind">The submitted name.</param>
    /// <param name="parsed">The kind, when it names one.</param>
    /// <returns>Whether the name is one of the three kinds.</returns>
    public static bool TryParseKind(string? kind, out ValuationScenarioKind parsed)
    {
        var trimmed = kind?.Trim();

        foreach (var candidate in Enum.GetValues<ValuationScenarioKind>())
        {
            if (string.Equals(candidate.ToString(), trimmed, StringComparison.OrdinalIgnoreCase))
            {
                parsed = candidate;
                return true;
            }
        }

        parsed = default;
        return false;
    }

    /// <summary>Normalises a submitted metric to <c>P/E</c> or <c>P/FFO</c>.</summary>
    /// <param name="metric">The submitted metric.</param>
    /// <returns>The normalised metric, or <c>null</c> when it names neither.</returns>
    public static string? NormalizeMetric(string? metric)
    {
        var trimmed = metric?.Trim();
        return PeerMetrics.FirstOrDefault(candidate =>
            string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static string Rate(decimal value) => value.ToString(RateFormat, CultureInfo.InvariantCulture);

    private static void Required(decimal? value, string parameter, string reason, List<ValuationAssumptionRefusal> refusals)
    {
        if (value is null)
        {
            refusals.Add(new(parameter, reason));
        }
    }

    private static List<ValuationAssumptionScenarioValue> ValidateScenarios(
        IReadOnlyList<ValuationAssumptionScenarioDraft>? submitted,
        List<ValuationAssumptionRefusal> refusals)
    {
        var parsed = new List<ValuationAssumptionScenarioValue>(3);

        if (submitted is null || submitted.Count == 0)
        {
            refusals.Add(new("scenarios",
                "A set must state all three scenarios — Bear, Base and Bull — with their probability, growth, discount rate, peer multiple and dividend growth."));
            return parsed;
        }

        var seen = new HashSet<ValuationScenarioKind>();
        var duplicate = false;

        for (var index = 0; index < submitted.Count; index++)
        {
            var scenario = submitted[index];

            if (!TryParseKind(scenario?.Kind, out var kind))
            {
                refusals.Add(new($"scenarios[{index}].kind",
                    $"'{scenario?.Kind}' is not a scenario kind. Bear, Base or Bull."));
                continue;
            }

            if (!seen.Add(kind))
            {
                duplicate = true;
                refusals.Add(new("scenarios",
                    $"The set states {kind} twice; exactly one row per scenario kind is recorded."));
                continue;
            }

            var path = $"scenarios[{kind}]";
            var complete = true;

            complete &= ScenarioValue(scenario!.Probability, $"{path}.probability",
                "A scenario must state its probability: the composite weights the scenarios by it.", refusals);
            complete &= ScenarioValue(scenario.GrowthRate, $"{path}.growthRate",
                "A scenario must state its growth rate: the discounted cash flow projects by it and the platform never assumes one.", refusals);
            complete &= ScenarioValue(scenario.DiscountRate, $"{path}.discountRate",
                "A scenario must state its discount rate: every present value divides by it and the platform never assumes one.", refusals);
            complete &= ScenarioValue(scenario.PeerMultiple, $"{path}.peerMultiple",
                "A scenario must state the peer multiple the multiples method applies.", refusals);
            complete &= ScenarioValue(scenario.DividendGrowthRate, $"{path}.dividendGrowthRate",
                "A scenario must state its dividend growth rate: the dividend discount model compounds by it and the platform never assumes one.", refusals);

            if (complete)
            {
                parsed.Add(new(
                    kind,
                    scenario.Probability!.Value,
                    scenario.GrowthRate!.Value,
                    scenario.DiscountRate!.Value,
                    scenario.PeerMultiple!.Value,
                    scenario.DividendGrowthRate!.Value));
            }
        }

        foreach (var kind in Enum.GetValues<ValuationScenarioKind>())
        {
            if (!seen.Contains(kind))
            {
                refusals.Add(new("scenarios",
                    $"The set states no {kind} scenario: a valuation is authored over Bear, Base and Bull, and a case cannot be invented."));
            }
        }

        if (duplicate)
        {
            return [];
        }

        // Fixed order, so the fingerprint and the reader's view of a set do not depend on the order it arrived in.
        parsed.Sort((left, right) => left.Kind.CompareTo(right.Kind));

        return parsed;
    }

    private static bool ScenarioValue(
        decimal? value,
        string parameter,
        string reason,
        List<ValuationAssumptionRefusal> refusals)
    {
        if (value is null)
        {
            refusals.Add(new(parameter, reason));
            return false;
        }

        return true;
    }

    private static void CheckProbabilities(
        IReadOnlyList<ValuationAssumptionScenarioValue> scenarios,
        List<ValuationAssumptionRefusal> refusals)
    {
        foreach (var scenario in scenarios)
        {
            if (scenario.Probability <= 0m || scenario.Probability > 1m)
            {
                refusals.Add(new($"scenarios[{scenario.Kind}].probability", string.Create(
                    CultureInfo.InvariantCulture,
                    $"A probability must be above 0 and at most 1; {scenario.Kind} is stated at {Rate(scenario.Probability)}.")));
            }
        }

        var total = scenarios.Sum(scenario => scenario.Probability);

        if (Math.Abs(total - 1m) > SumTolerance)
        {
            refusals.Add(new("probabilities", string.Create(
                CultureInfo.InvariantCulture,
                $"The three probabilities sum to {total.ToString(RateFormat, CultureInfo.InvariantCulture)}, not 1 (the tolerance is {SumTolerance.ToString(RateFormat, CultureInfo.InvariantCulture)}).")));
        }
    }

    private static void CheckDiscountRates(
        IReadOnlyList<ValuationAssumptionScenarioValue> scenarios,
        decimal terminalGrowthRate,
        List<ValuationAssumptionRefusal> refusals)
    {
        foreach (var scenario in scenarios)
        {
            if (scenario.DiscountRate <= terminalGrowthRate)
            {
                refusals.Add(new($"scenarios[{scenario.Kind}].discountRate", string.Create(
                    CultureInfo.InvariantCulture,
                    $"The discount rate must be strictly above the terminal growth rate: {scenario.Kind} discounts at {Rate(scenario.DiscountRate)} against a terminal growth of {Rate(terminalGrowthRate)}, and a terminal value divides by the difference.")));
            }
        }
    }

    private static (decimal Peer, decimal DiscountedCashFlow, decimal DividendDiscount) CheckMethodWeights(
        ValuationAssumptionDraft draft,
        List<ValuationAssumptionRefusal> refusals)
    {
        var weights = (
            Peer: draft.PeerMultipleWeight ?? 0m,
            DiscountedCashFlow: draft.DiscountedCashFlowWeight ?? 0m,
            DividendDiscount: draft.DividendDiscountWeight ?? 0m);

        if (draft.PeerMultipleWeight is null ||
            draft.DiscountedCashFlowWeight is null ||
            draft.DividendDiscountWeight is null)
        {
            // The blank was already named by the required-parameter pass; the sum cannot be checked without it.
            return weights;
        }

        foreach (var (name, value) in new[]
                 {
                     ("peerMultiple", weights.Peer),
                     ("discountedCashFlow", weights.DiscountedCashFlow),
                     ("dividendDiscount", weights.DividendDiscount),
                 })
        {
            if (value < 0m || value > 1m)
            {
                refusals.Add(new($"methodWeights.{name}", string.Create(
                    CultureInfo.InvariantCulture,
                    $"A method weight must sit between 0 and 1; methodWeights.{name} is {Rate(value)}.")));
            }
        }

        var total = weights.Peer + weights.DiscountedCashFlow + weights.DividendDiscount;

        if (Math.Abs(total - 1m) > SumTolerance)
        {
            refusals.Add(new("methodWeights", string.Create(
                CultureInfo.InvariantCulture,
                $"The method weights sum to {total.ToString(RateFormat, CultureInfo.InvariantCulture)}, not 1 (the tolerance is {SumTolerance.ToString(RateFormat, CultureInfo.InvariantCulture)}): the composite weights the methods by the analyst's own numbers.")));
        }

        return weights;
    }

    private static void CheckMargin(decimal? margin, List<ValuationAssumptionRefusal> refusals)
    {
        if (margin is not { } value)
        {
            return;
        }

        // DEC-185 point 7: the band is (0, 1), not [0, 1). A margin of zero states no margin of safety at all — it would make
        // the maximum price a synonym for the composite — and WAVE-4.6's binding constraint refuses it with a 400 naming it.
        if (value <= 0m || value >= 1m)
        {
            refusals.Add(new("marginOfSafety", string.Create(
                CultureInfo.InvariantCulture,
                $"A margin of safety must sit strictly between 0 and 1; {Rate(value)} would make the maximum price zero (a margin of one) or a synonym for the composite (a margin of zero), and neither is a price the analyst can have meant.")));
        }
    }

    private static List<ValuationAssumptionPeerValue> CheckPeers(
        IReadOnlyList<ValuationAssumptionPeerDraft>? submitted,
        List<ValuationAssumptionRefusal> refusals)
    {
        var peers = new List<ValuationAssumptionPeerValue>();

        if (submitted is null)
        {
            return peers;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < submitted.Count; index++)
        {
            var peer = submitted[index];
            var path = $"peers[{index}]";

            if (peer is null)
            {
                refusals.Add(new(path, "A peer reference is empty."));
                continue;
            }

            // A ticker symbol is canonical in upper case: two spellings of one peer would otherwise be two references,
            // and the duplicate check and the cohort's "the subject is never its own peer" rule both compare symbols.
            var symbol = (peer.Symbol?.Trim() ?? string.Empty).ToUpperInvariant();
            var source = peer.Source?.Trim() ?? string.Empty;
            var caveat = string.IsNullOrWhiteSpace(peer.Caveat) ? null : peer.Caveat.Trim();
            var complete = true;

            if (symbol.Length == 0)
            {
                refusals.Add(new($"{path}.symbol", "A peer reference must name the peer's symbol."));
                complete = false;
            }
            else if (symbol.Length > MaximumSymbolLength)
            {
                refusals.Add(new($"{path}.symbol", $"A peer symbol may be at most {MaximumSymbolLength} characters."));
                complete = false;
            }

            var metric = NormalizeMetric(peer.Metric);

            if (metric is null)
            {
                refusals.Add(new($"{path}.metric",
                    $"'{peer.Metric}' is not a peer metric. P/E or P/FFO."));
                complete = false;
            }

            if (peer.Multiple is not { } multiple || multiple <= 0m)
            {
                refusals.Add(new($"{path}.multiple",
                    "A peer multiple must be stated and positive: a multiple of zero claims a company worth nothing."));
                complete = false;
            }

            if (source.Length == 0)
            {
                refusals.Add(new($"{path}.source",
                    "A peer multiple must name its source: a number nobody can trace is not evidence."));
                complete = false;
            }
            else if (source.Length > MaximumSourceLength)
            {
                refusals.Add(new($"{path}.source", $"A peer source may be at most {MaximumSourceLength} characters."));
                complete = false;
            }

            if (peer.AsOf is null)
            {
                refusals.Add(new($"{path}.asOf",
                    "A peer multiple must state the date it describes: a multiple without a date cannot be compared with one that has it."));
                complete = false;
            }

            if (caveat is not null && caveat.Length > MaximumCaveatLength)
            {
                refusals.Add(new($"{path}.caveat", $"A peer caveat may be at most {MaximumCaveatLength} characters."));
                complete = false;
            }

            if (!complete || metric is null || peer.Multiple is not { } value || peer.AsOf is not { } asOf)
            {
                continue;
            }

            if (!seen.Add($"{symbol}\u001f{metric}"))
            {
                refusals.Add(new("peers",
                    $"The set states {symbol} at {metric} twice; one reference per peer and metric is recorded."));
                continue;
            }

            peers.Add(new(symbol, metric, value, source, asOf.Date, caveat));
        }

        peers.Sort((left, right) =>
        {
            var bySymbol = string.CompareOrdinal(left.Symbol, right.Symbol);
            return bySymbol != 0 ? bySymbol : string.CompareOrdinal(left.Metric, right.Metric);
        });

        return peers;
    }
}

