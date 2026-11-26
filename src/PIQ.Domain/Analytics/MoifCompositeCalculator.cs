using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The composite intelligence of one opportunity (WI-0025): the seven MOIF sub-scores aggregated into the core
/// platform metrics, together with the evidence fingerprint of everything the calculation read.
/// </summary>
/// <param name="IsAssessable">Whether any dimension could be scored at all.</param>
/// <param name="OpportunityScore">Aggregated opportunity quality 0–100.</param>
/// <param name="RiskScore">Measured downside 0–100, where higher is riskier.</param>
/// <param name="ConfidenceScore">Evidence depth 0–100.</param>
/// <param name="PredictabilityScore">Environment stability 0–100.</param>
/// <param name="EventSensitivityScore">How much a recorded event moves the scores, 0–100.</param>
/// <param name="ThesisHealthScore">Recorded thesis health, when the thesis was assessable.</param>
/// <param name="Scorecard">The seven sub-scores the composite was aggregated from.</param>
/// <param name="Rationale">Explanation produced by the same calculation.</param>
/// <param name="EvidenceFingerprint">Digest of the evidence the calculation read (DEC-026, DEC-039).</param>
/// <param name="Evidence">The component scores and the facts behind them, one line each.</param>
/// <param name="WeightVersion">Version of the weight set the opportunity score was a weighted mean of (DEC-115).</param>
/// <param name="WeightFingerprint">Digest of that weight set, so a score can be tied to the contract that produced it.</param>
public sealed record MoifCompositeResult(
    bool IsAssessable,
    decimal OpportunityScore,
    decimal RiskScore,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal EventSensitivityScore,
    decimal? ThesisHealthScore,
    MoifScorecard Scorecard,
    string Rationale,
    string EvidenceFingerprint,
    IReadOnlyList<string> Evidence,
    string WeightVersion,
    string WeightFingerprint);

/// <summary>
/// Aggregates the MOIF dimensions into <see cref="PIQ.Domain.Models.OpportunityMetrics"/>'s core scores (WI-0025).
/// </summary>
/// <remarks>
/// <para>
/// The composite is a weighted mean over the dimensions the evidence could score, never over all seven: a dimension
/// with no evidence removes its weight instead of contributing a zero. The weights encode the platform's judgment
/// about what makes an opportunity — business strength and thesis integrity carry most of it, contract selection
/// and historical analogues least — and they are domain constants rather than configuration, so changing what an
/// opportunity score means is a reviewed decision instead of an appsettings edit.
/// </para>
/// <para>
/// The other four scores are not derived from the sub-scores by different arithmetic. Confidence is
/// <see cref="EvidenceDepthCalculator"/>, Predictability is <see cref="PredictabilityCalculator"/>, risk is
/// <see cref="RiskProfileScorer"/> and event sensitivity is <see cref="EventSensitivityCalculator"/> — one
/// definition each, shared with the expectation-governance engine (DEC-037, DEC-041).
/// </para>
/// </remarks>
public static class MoifCompositeCalculator
{
    /// <summary>Weight of the market-structure dimension in the opportunity score.</summary>
    public const decimal MarketStructureWeight = 0.10m;

    /// <summary>Weight of the security-strength dimension in the opportunity score.</summary>
    public const decimal SecurityStrengthWeight = 0.25m;

    /// <summary>Weight of the technical-confirmation dimension in the opportunity score.</summary>
    public const decimal TechnicalConfirmationWeight = 0.15m;

    /// <summary>Weight of the contract-quality dimension in the opportunity score.</summary>
    public const decimal ContractQualityWeight = 0.10m;

    /// <summary>Weight of the risk/reward dimension in the opportunity score.</summary>
    public const decimal RiskRewardWeight = 0.15m;

    /// <summary>Weight of the historical-analogue dimension in the opportunity score.</summary>
    public const decimal HistoricalAnalogueWeight = 0.10m;

    /// <summary>Weight of the thesis-integrity dimension in the opportunity score.</summary>
    public const decimal ThesisIntegrityWeight = 0.15m;

    /// <summary>Computes every composite score for one snapshot of recorded facts.</summary>
    /// <param name="context">Recorded facts the calculation may read.</param>
    /// <returns>The composite scores, their sub-scores and the evidence they used.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifCompositeResult Compute(MoifScoringContext context) =>
        Compute(context, MoifWeightSet.Baseline);

    /// <summary>
    /// Computes every composite score for one snapshot of recorded facts under a named weight set (<c>WI-0145</c>).
    /// </summary>
    /// <remarks>
    /// The weights are the only thing the overload changes: the seven sub-scores, the four companion scores and the
    /// evidence fingerprint are the same arithmetic either way. The result names the version it used, so a stored score
    /// can be read back against the contract that produced it (<c>DEC-115</c>).
    /// </remarks>
    /// <param name="context">Recorded facts the calculation may read.</param>
    /// <param name="weights">The weight set the opportunity score is a mean under.</param>
    /// <returns>The composite scores, their sub-scores and the evidence they used.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static MoifCompositeResult Compute(MoifScoringContext context, MoifWeightSet weights)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(weights);

        var scorecard = MoifScoringEngine.Score(context);
        var risk = RiskProfileScorer.Measure(context, scorecard);
        var confidence = EvidenceDepthCalculator.Measure(context, scorecard);
        var predictability = PredictabilityCalculator.Measure(context);
        var sensitivity = EventSensitivityCalculator.Measure(context);

        var opportunityScore = MoifScoring.WeightedMean(
            (weights.MarketStructureWeight, Score(scorecard, MoifDimension.MarketStructure)),
            (weights.SecurityStrengthWeight, Score(scorecard, MoifDimension.SecurityStrength)),
            (weights.TechnicalConfirmationWeight, Score(scorecard, MoifDimension.TechnicalConfirmation)),
            (weights.ContractQualityWeight, Score(scorecard, MoifDimension.ContractQuality)),
            (weights.RiskRewardWeight, Score(scorecard, MoifDimension.RiskReward)),
            (weights.HistoricalAnalogueWeight, Score(scorecard, MoifDimension.HistoricalAnalogue)),
            (weights.ThesisIntegrityWeight, Score(scorecard, MoifDimension.ThesisIntegrity)));

        var thesis = scorecard.ThesisIntegrity;
        var thesisHealth = thesis.IsAvailable ? thesis.Score : (decimal?)null;

        var evidence = new List<string>();
        foreach (var subScore in scorecard.All)
        {
            evidence.Add(subScore.IsAvailable
                ? string.Format(CultureInfo.InvariantCulture, "{0} {1} (available)",
                    subScore.Dimension,
                    MoifScoring.Format(subScore.Score))
                : string.Format(CultureInfo.InvariantCulture, "{0} unavailable: {1}",
                    subScore.Dimension,
                    subScore.Rationale));
        }

        evidence.Add(risk.Rationale);
        evidence.Add(confidence.Rationale);
        evidence.Add(predictability.Rationale);
        evidence.Add(sensitivity.Rationale);

        var rationale = string.Create(CultureInfo.InvariantCulture, $"Opportunity {MoifScoring.Format(opportunityScore ?? 0m)} from {scorecard.AvailableCount} of 7 dimension(s); risk {MoifScoring.Format(risk.Score)}, confidence {MoifScoring.Format(confidence.Score)}, predictability {MoifScoring.Format(predictability.Score)}, event sensitivity {MoifScoring.Format(sensitivity.Score)}, thesis health {MoifScoring.Format(thesisHealth)}. Weights {weights.Version}.");

        return new MoifCompositeResult(
            IsAssessable: opportunityScore is not null,
            OpportunityScore: MoifScoring.Round(opportunityScore ?? 0m),
            RiskScore: risk.Score,
            ConfidenceScore: confidence.Score,
            PredictabilityScore: predictability.Score,
            EventSensitivityScore: sensitivity.Score,
            ThesisHealthScore: thesisHealth,
            Scorecard: scorecard,
            Rationale: rationale,
            EvidenceFingerprint: Fingerprint(context, scorecard, risk, confidence, predictability, sensitivity),
            Evidence: evidence,
            WeightVersion: weights.Version,
            WeightFingerprint: weights.Fingerprint);
    }

    /// <summary>
    /// Digest of the evidence the composite was computed from. Two calculations over the same recorded facts produce
    /// the same fingerprint, so a caller can tell "the scores were recomputed from what we already had" from "the
    /// evidence moved" (the property DEC-033 established for thesis health).
    /// </summary>
    private static string Fingerprint(
        MoifScoringContext context,
        MoifScorecard scorecard,
        RiskProfileResult risk,
        EvidenceDepthResult confidence,
        EnvironmentStabilityResult predictability,
        EventSensitivityResult sensitivity)
    {
        var builder = new StringBuilder();

        foreach (var subScore in scorecard.All)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{subScore.Dimension}|{(subScore.IsAvailable ? "1" : "0")}|{subScore.Score:0.##};");
        }

        builder.Append(CultureInfo.InvariantCulture,
            $"risk|{risk.Score:0.##}|confidence|{confidence.Score:0.##}|predictability|{predictability.Score:0.##}|sensitivity|{sensitivity.Score:0.##};");

        foreach (var bar in context.OrderedBars)
        {
            builder.Append(CultureInfo.InvariantCulture, $"bar|{bar.TradingDate:yyyy-MM-dd}|{bar.Close:0.####}|{bar.Volume};");
        }

        foreach (var period in context.OrderedFinancials)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"fy|{period.PeriodEndDate:yyyy-MM-dd}|{period.Revenue:0.####}|{period.GrossMarginPercent:0.##}|{period.FreeCashFlow:0.####};");
        }

        foreach (var contract in context.Contracts.OrderBy(contract => contract.ContractId, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"opt|{contract.ContractId}|{contract.Strike:0.####}|{contract.Bid:0.####}|{contract.Ask:0.####}|{contract.OpenInterest};");
        }

        foreach (var recorded in context.Events.OrderBy(recorded => recorded.EventDate).ThenBy(recorded => recorded.Title, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"evt|{recorded.EventDate:yyyy-MM-dd}|{recorded.EventType}|{recorded.Title};");
        }

        if (context.Thesis is { } thesis)
        {
            builder.Append(CultureInfo.InvariantCulture, $"thesis|{thesis.ThesisId:N}|{thesis.LifecycleState};");
            foreach (var assumption in thesis.Assumptions.OrderBy(assumption => assumption.AssumptionId))
            {
                builder.Append(CultureInfo.InvariantCulture,
                    $"asm|{assumption.AssumptionId:N}|{assumption.ValidationStatus}|{assumption.ConfidenceScore:0.##};");
            }
        }

        builder.Append(CultureInfo.InvariantCulture,
            $"depth|{context.KnowledgeArtifactCount}|{context.News.Count}|{context.Expectations.Count}|{context.Performance.Count};");

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static decimal? Score(MoifScorecard scorecard, MoifDimension dimension)
    {
        var subScore = scorecard[dimension];

        return subScore.IsAvailable ? subScore.Score : null;
    }
}
