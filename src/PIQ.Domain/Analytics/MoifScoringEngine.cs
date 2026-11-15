namespace PIQ.Domain.Analytics;

/// <summary>
/// Runs the seven MOIF dimensions over one snapshot of recorded facts (WI-0024). The engine owns no arithmetic
/// of its own: each dimension is a pure function of the same context, so a sub-score can be reproduced from the
/// evidence it names and two dimensions can never disagree about an input they share.
/// </summary>
public static class MoifScoringEngine
{
    /// <summary>Scores all seven dimensions.</summary>
    /// <param name="context">Recorded facts the dimensions may read.</param>
    /// <returns>The scorecard, including which dimensions the evidence could not score.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifScorecard Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return new MoifScorecard(
            MarketStructureScorer.Score(context),
            SecurityStrengthScorer.Score(context),
            TechnicalConfirmationScorer.Score(context),
            ContractQualityScorer.Score(context),
            RiskRewardScorer.Score(context),
            HistoricalAnalogueScorer.Score(context),
            ThesisIntegrityScorer.Score(context));
    }
}
