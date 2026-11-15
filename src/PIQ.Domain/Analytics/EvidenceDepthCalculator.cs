namespace PIQ.Domain.Analytics;

/// <summary>
/// How deep the recorded evidence behind an opportunity is — the platform's <b>Confidence</b> score (WI-0025,
/// WI-0026).
/// </summary>
/// <param name="IsMeasurable">Whether any evidence at all was recorded.</param>
/// <param name="Score">Evidence depth 0–100.</param>
/// <param name="Rationale">Explanation produced with the score.</param>
/// <param name="Evidence">The counts the score was derived from.</param>
public sealed record EvidenceDepthResult(
    bool IsMeasurable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Computes <b>Confidence</b> as evidence depth: how much recorded evidence stands behind an opportunity, not how
/// stable its environment is (WI-0026). Two different questions, two different functions — collapsing them into
/// one number is the failure this split exists to prevent.
/// </summary>
/// <remarks>
/// Every component counts recorded rows: how many of the seven MOIF dimensions the evidence could actually score,
/// how many financial periods, bars, assumptions, expectations and knowledge items exist. Zero evidence therefore
/// means zero confidence — unlike thesis health, where zero evidence is explicitly <em>not</em> zero health
/// (<see cref="ThesisHealthCalculator"/>). The distinction is deliberate: confidence is a statement about the
/// evidence, and an opportunity nobody has researched has none.
/// </remarks>
public static class EvidenceDepthCalculator
{
    /// <summary>Weight of how many MOIF dimensions were scoreable.</summary>
    public const decimal DimensionCoverageWeight = 0.35m;

    /// <summary>Weight of the number of reported financial periods.</summary>
    public const decimal FinancialDepthWeight = 0.15m;

    /// <summary>Weight of the length of the recorded price series.</summary>
    public const decimal PriceDepthWeight = 0.15m;

    /// <summary>Weight of the number of recorded assumptions.</summary>
    public const decimal AssumptionDepthWeight = 0.15m;

    /// <summary>Weight of the number of recorded expectations.</summary>
    public const decimal ExpectationDepthWeight = 0.10m;

    /// <summary>Weight of recorded news and knowledge artifacts.</summary>
    public const decimal KnowledgeDepthWeight = 0.10m;

    /// <summary>Financial periods at which the depth component scores 100: two years of quarters.</summary>
    public const decimal FullFinancialDepth = 8m;

    /// <summary>Bars at which the price component scores 100: one trading year.</summary>
    public const decimal FullPriceDepth = 252m;

    /// <summary>Assumptions at which the assumption component scores 100.</summary>
    public const decimal FullAssumptionDepth = 5m;

    /// <summary>Expectations at which the expectation component scores 100.</summary>
    public const decimal FullExpectationDepth = 4m;

    /// <summary>News items plus knowledge artifacts at which the knowledge component scores 100.</summary>
    public const decimal FullKnowledgeDepth = 10m;

    /// <summary>Measures the depth of recorded evidence.</summary>
    /// <param name="context">Recorded facts the measurement may read.</param>
    /// <param name="scorecard">The MOIF sub-scores, whose availability proves the evidence reached the dimensions.</param>
    /// <returns>The evidence-depth score with its components.</returns>
    /// <exception cref="ArgumentNullException">A reference argument is null.</exception>
    public static EvidenceDepthResult Measure(MoifScoringContext context, MoifScorecard scorecard)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(scorecard);

        var financialCount = context.OrderedFinancials.Count;
        var barCount = context.OrderedBars.Count;
        var assumptionCount = context.Thesis?.Assumptions.Count ?? 0;
        var expectationCount = context.Expectations.Count;
        var knowledgeCount = context.News.Count + context.KnowledgeArtifactCount;

        var coverage = MoifScoring.Scale(scorecard.AvailableCount, 0m, 7m);
        var financials = MoifScoring.Scale(financialCount, 0m, FullFinancialDepth);
        var prices = MoifScoring.Scale(barCount, 0m, FullPriceDepth);
        var assumptions = MoifScoring.Scale(assumptionCount, 0m, FullAssumptionDepth);
        var expectations = MoifScoring.Scale(expectationCount, 0m, FullExpectationDepth);
        var knowledge = MoifScoring.Scale(knowledgeCount, 0m, FullKnowledgeDepth);

        var score = MoifScoring.WeightedMean(
            (DimensionCoverageWeight, coverage),
            (FinancialDepthWeight, financials),
            (PriceDepthWeight, prices),
            (AssumptionDepthWeight, assumptions),
            (ExpectationDepthWeight, expectations),
            (KnowledgeDepthWeight, knowledge)) ?? 0m;

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} of 7 MOIF dimension(s) scoreable, scoring {1}",
                scorecard.AvailableCount,
                MoifScoring.Format(coverage)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} financial period(s), {1} bar(s), {2} assumption(s), {3} expectation(s), {4} knowledge item(s)",
                financialCount,
                barCount,
                assumptionCount,
                expectationCount,
                knowledgeCount),
        };

        var measurable = financialCount + barCount + assumptionCount + expectationCount + knowledgeCount > 0
                         || scorecard.AvailableCount > 0;

        var rationale = measurable
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Evidence depth {MoifScoring.Format(score)}: the recorded facts let {scorecard.AvailableCount} of 7 dimensions be scored and supply {financialCount} reported period(s), {barCount} bar(s), {assumptionCount} assumption(s), {expectationCount} expectation(s) and {knowledgeCount} knowledge item(s).")
            : "No evidence of any kind is recorded against the opportunity, so confidence is zero: nothing has been researched yet.";

        return new EvidenceDepthResult(measurable, MoifScoring.Round(score), rationale, evidence);
    }
}
