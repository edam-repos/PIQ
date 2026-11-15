namespace PIQ.Domain.Analytics;

/// <summary>
/// The opportunity's measured downside — the platform's <b>RiskScore</b> (WI-0025). A higher number is more risk,
/// which is the opposite of every other composite score, so the direction is stated wherever it is used.
/// </summary>
/// <param name="IsMeasurable">Whether any downside could be measured from recorded facts.</param>
/// <param name="Score">Risk 0–100; higher is riskier.</param>
/// <param name="Rationale">Explanation produced with the score.</param>
/// <param name="Evidence">The observations the score was derived from.</param>
public sealed record RiskProfileResult(
    bool IsMeasurable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Computes <b>RiskScore</b> from recorded downside evidence (WI-0025): how far the series has already fallen, how
/// little room there is to the recorded fifty-two-week low, how volatile the security is relative to the market,
/// what the market pays for the earnings, and how strong the recorded thesis is.
/// </summary>
/// <remarks>
/// Risk is about <em>downside</em>; <see cref="PredictabilityCalculator"/> is about <em>stability over time</em>.
/// They share volatility as a fact but not as a question: a quiet environment with a thesis in tatters is a risky
/// opportunity, and a volatile environment with every assumption validated is a risky one for a different reason.
/// Keeping the overlap explicit is better than pretending the two measures are independent.
/// </remarks>
public static class RiskProfileScorer
{
    /// <summary>Weight of the recorded maximum drawdown.</summary>
    public const decimal DrawdownWeight = 0.25m;

    /// <summary>Weight of the distance down to the recorded fifty-two-week low.</summary>
    public const decimal DownsideDistanceWeight = 0.20m;

    /// <summary>Weight of the recorded beta.</summary>
    public const decimal BetaWeight = 0.15m;

    /// <summary>Weight of the recorded earnings multiple.</summary>
    public const decimal ValuationWeight = 0.15m;

    /// <summary>Weight of the recorded thesis health, inverted.</summary>
    public const decimal ThesisWeight = 0.25m;

    /// <summary>Drawdown, in percent, that counts as fully material risk.</summary>
    public const decimal MaterialDrawdownPercent = 50m;

    /// <summary>Distance above the fifty-two-week low, in percent of price, that counts as no downside risk.</summary>
    public const decimal SafeDownsideDistancePercent = 50m;

    /// <summary>Beta that counts as no market risk.</summary>
    public const decimal CalmBeta = 0.8m;

    /// <summary>Beta that counts as fully material market risk.</summary>
    public const decimal VolatileBeta = 2.5m;

    /// <summary>Earnings multiple that counts as no valuation risk.</summary>
    public const decimal CheapMultiple = 10m;

    /// <summary>Earnings multiple that counts as fully material valuation risk.</summary>
    public const decimal ExpensiveMultiple = 60m;

    /// <summary>Measures the recorded downside.</summary>
    /// <param name="context">Recorded facts the measurement may read.</param>
    /// <param name="scorecard">The MOIF sub-scores, whose thesis dimension supplies thesis risk.</param>
    /// <returns>The risk score with its components.</returns>
    /// <exception cref="ArgumentNullException">A reference argument is null.</exception>
    public static RiskProfileResult Measure(MoifScoringContext context, MoifScorecard scorecard)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(scorecard);

        var evidence = new List<string>();
        var closes = context.OrderedBars.Select(bar => bar.Close).ToArray();

        decimal? drawdownRisk = null;
        if (closes.Length >= 2 && closes.All(close => close > 0m))
        {
            var drawdown = MoifScoring.MaximumDrawdownPercent(closes);
            drawdownRisk = MoifScoring.Scale(drawdown, 0m, MaterialDrawdownPercent);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "recorded maximum drawdown {0}% over {1} bar(s), risk {2}",
                MoifScoring.Format(drawdown),
                closes.Length,
                MoifScoring.Format(drawdownRisk.Value)));
        }

        decimal? distanceRisk = null;
        var price = context.LastRecordedPrice;
        if (price is > 0m && context.Market is { YearLow: > 0m } market && market.YearLow < price.Value)
        {
            var distance = (price.Value - market.YearLow) / price.Value * 100m;
            distanceRisk = MoifScoring.Scale(SafeDownsideDistancePercent - distance, 0m, SafeDownsideDistancePercent);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "price sits {0}% above the recorded low of {1}, downside risk {2}",
                MoifScoring.Format(distance),
                MoifScoring.Format(market.YearLow),
                MoifScoring.Format(distanceRisk.Value)));
        }

        decimal? betaRisk = null;
        if (context.Market is { Beta: > 0m } betaMarket)
        {
            betaRisk = MoifScoring.Scale(betaMarket.Beta, CalmBeta, VolatileBeta);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "beta {0}, market risk {1}",
                MoifScoring.Format(betaMarket.Beta),
                MoifScoring.Format(betaRisk.Value)));
        }

        decimal? valuationRisk = null;
        if (context.Market is { PERatio: > 0m } valuedMarket)
        {
            valuationRisk = MoifScoring.Scale(valuedMarket.PERatio, CheapMultiple, ExpensiveMultiple);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "price-to-earnings {0}, valuation risk {1}",
                MoifScoring.Format(valuedMarket.PERatio),
                MoifScoring.Format(valuationRisk.Value)));
        }

        decimal? thesisRisk = null;
        var thesis = scorecard.ThesisIntegrity;
        if (thesis.IsAvailable)
        {
            thesisRisk = 100m - thesis.Score;
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "thesis integrity {0}, thesis risk {1}",
                MoifScoring.Format(thesis.Score),
                MoifScoring.Format(thesisRisk.Value)));
        }

        var score = MoifScoring.WeightedMean(
            (DrawdownWeight, drawdownRisk),
            (DownsideDistanceWeight, distanceRisk),
            (BetaWeight, betaRisk),
            (ValuationWeight, valuationRisk),
            (ThesisWeight, thesisRisk));

        if (score is null)
        {
            return new RiskProfileResult(
                IsMeasurable: false,
                Score: 0m,
                "No price series, market snapshot or thesis is recorded, so no downside can be measured.",
                evidence);
        }

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Risk {MoifScoring.Format(score.Value)} (higher is riskier): drawdown {MoifScoring.Format(drawdownRisk)}, downside distance {MoifScoring.Format(distanceRisk)}, beta {MoifScoring.Format(betaRisk)}, valuation {MoifScoring.Format(valuationRisk)} and thesis {MoifScoring.Format(thesisRisk)}.");

        return new RiskProfileResult(IsMeasurable: true, MoifScoring.Round(score.Value), rationale, evidence);
    }
}
