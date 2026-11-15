using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Dimension 1 of the MOIF: <b>Market Structure</b> — is the environment favourable? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// Three recorded facts answer it: where the current price sits inside its fifty-two-week range (a lower
/// position is better timing, because the reward to the recorded range is larger), how far the recorded
/// consensus target sits above the price, and how volatile the security is. Beta is the volatility proxy the
/// canonical model records; a beta of 1 scores 100 and a beta of 2.5 scores 0, so a violent security cannot
/// claim a favourable environment.
/// </remarks>
public static class MarketStructureScorer
{
    /// <summary>Weight of the position within the fifty-two-week range.</summary>
    public const decimal RangePositionWeight = 0.40m;

    /// <summary>Weight of the recorded consensus-target upside.</summary>
    public const decimal TargetUpsideWeight = 0.40m;

    /// <summary>Weight of the recorded volatility.</summary>
    public const decimal VolatilityWeight = 0.20m;

    /// <summary>Upside at which the target component scores 100.</summary>
    public const decimal FullUpsidePercent = 25m;

    /// <summary>Beta that scores 100: the market's own volatility.</summary>
    public const decimal NeutralBeta = 1m;

    /// <summary>Distance above <see cref="NeutralBeta"/> at which the volatility component scores 0.</summary>
    public const decimal BetaBand = 1.5m;

    /// <summary>Scores the dimension from the recorded market snapshot and price series.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.MarketStructure;
        var market = context.Market;

        if (market is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No market snapshot is recorded, so there is no recorded environment to score.");
        }

        if (market.YearHigh <= market.YearLow)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The recorded fifty-two-week high is not above its low, so the price has no measurable position in a range.");
        }

        var price = context.LastRecordedPrice;
        if (price is null or <= 0m)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No positive price is recorded, so neither range position nor target upside is computable.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "price {0}, 52-week range {1} – {2}",
                MoifScoring.Format(price.Value),
                MoifScoring.Format(market.YearLow),
                MoifScoring.Format(market.YearHigh)),
        };

        // A price outside the recorded range is clamped into it: the range is a recorded fact, and a stale price
        // must not produce a position of -8 % or 118 %.
        var position = (Math.Clamp(price.Value, market.YearLow, market.YearHigh) - market.YearLow)
                       / (market.YearHigh - market.YearLow);
        var rangeScore = MoifScoring.Scale(1m - position, 0m, 1m);
        evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "range position {0}% from the low, scoring {1}",
            MoifScoring.Format(position * 100m),
            MoifScoring.Format(rangeScore)));

        decimal? upsideScore = null;
        if (market.TargetPrice > 0m)
        {
            var upside = (market.TargetPrice - price.Value) / price.Value * 100m;
            upsideScore = MoifScoring.Scale(upside, 0m, FullUpsidePercent);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "consensus target {0} implies {1}% upside, scoring {2}",
                MoifScoring.Format(market.TargetPrice),
                MoifScoring.Format(upside),
                MoifScoring.Format(upsideScore.Value)));
        }
        else
        {
            evidence.Add("no consensus target is recorded, so the upside component is not scored");
        }

        decimal? volatilityScore = null;
        if (market.Beta > 0m)
        {
            volatilityScore = MoifScoring.Scale(NeutralBeta + BetaBand - market.Beta, 0m, BetaBand);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "beta {0} scoring {1}",
                MoifScoring.Format(market.Beta),
                MoifScoring.Format(volatilityScore.Value)));
        }
        else
        {
            evidence.Add("no beta is recorded, so the volatility component is not scored");
        }

        var score = MoifScoring.WeightedMean(
            (RangePositionWeight, rangeScore),
            (TargetUpsideWeight, upsideScore),
            (VolatilityWeight, volatilityScore));

        if (score is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No component of the market structure could be computed from the recorded facts.");
        }

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Price sits {MoifScoring.Format(position * 100m)}% of the way up its recorded fifty-two-week range, the target component scores {MoifScoring.Format(upsideScore)} and the volatility component {MoifScoring.Format(volatilityScore)}; the weighted mean over the components that were recorded is {MoifScoring.Format(score.Value)}.");

        return MoifSubScore.Available(dimension, score.Value, rationale, evidence);
    }
}

/// <summary>
/// Dimension 2 of the MOIF: <b>Security Strength</b> — is the business strong? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// Read from the latest reported period and its prior-year counterpart: profitability (gross and net margin),
/// reported growth (through <see cref="FinancialGrowthCalculator"/>, so there is one definition of year over
/// year), the cash the business generates, and what the market pays for it. A period that reports no revenue
/// cannot support any of the margin components and the dimension is unavailable rather than scored low.
/// </remarks>
public static class SecurityStrengthScorer
{
    /// <summary>Weight of reported profitability.</summary>
    public const decimal ProfitabilityWeight = 0.35m;

    /// <summary>Weight of reported growth.</summary>
    public const decimal GrowthWeight = 0.30m;

    /// <summary>Weight of free-cash-flow generation.</summary>
    public const decimal CashQualityWeight = 0.20m;

    /// <summary>Weight of the recorded valuation multiple.</summary>
    public const decimal ValuationWeight = 0.15m;

    /// <summary>Gross margin at which the profitability component scores 100.</summary>
    public const decimal FullGrossMarginPercent = 50m;

    /// <summary>Net margin at which the profitability component scores 100.</summary>
    public const decimal FullNetMarginPercent = 20m;

    /// <summary>Revenue growth at which the growth component scores 100.</summary>
    public const decimal FullRevenueGrowthPercent = 25m;

    /// <summary>Free-cash-flow margin that scores 100.</summary>
    public const decimal FullFreeCashFlowMarginPercent = 25m;

    /// <summary>Free-cash-flow margin that scores 0.</summary>
    public const decimal FloorFreeCashFlowMarginPercent = -5m;

    /// <summary>Price-to-earnings multiple that scores 100.</summary>
    public const decimal CheapestEarningsMultiple = 10m;

    /// <summary>Price-to-earnings multiple that scores 0.</summary>
    public const decimal MostExpensiveEarningsMultiple = 60m;

    /// <summary>Scores the dimension from the recorded financial history.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.SecurityStrength;
        var periods = context.OrderedFinancials;

        if (periods.Count == 0)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No reported financial period is recorded, so the strength of the business has no evidence.");
        }

        var latest = periods[^1];
        if (latest.Revenue <= 0m)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The latest reported period carries no revenue, so no margin or cash-conversion ratio is computable.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "latest period {0:yyyy-MM-dd}: revenue {1}, gross margin {2}%, net margin {3}%",
                latest.PeriodEndDate,
                MoifScoring.Format(latest.Revenue),
                MoifScoring.Format(latest.GrossMarginPercent),
                MoifScoring.Format(latest.NetIncomeMarginPercent)),
        };

        var grossMarginScore = MoifScoring.Scale(latest.GrossMarginPercent, 0m, FullGrossMarginPercent);
        var netMarginScore = MoifScoring.Scale(
            latest.Revenue > 0m ? latest.NetIncome / latest.Revenue * 100m : 0m,
            0m,
            FullNetMarginPercent);
        var profitability = MoifScoring.WeightedMean((0.5m, grossMarginScore), (0.5m, netMarginScore));

        var latestGrowth = FinancialGrowthCalculator.Latest(periods);
        decimal? growthScore = null;
        if (latestGrowth is { RevenueGrowthPercent: { } revenueGrowth, ComparisonPeriodEndDate: { } comparison })
        {
            growthScore = MoifScoring.Scale(revenueGrowth, 0m, FullRevenueGrowthPercent);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "prior-year revenue growth {0}% against {1:yyyy-MM-dd}, scoring {2}",
                MoifScoring.Format(revenueGrowth),
                comparison,
                MoifScoring.Format(growthScore.Value)));
        }
        else
        {
            evidence.Add("no prior-year period is recorded or its revenue base is non-positive, so growth is not scored");
        }

        var cashMargin = latest.FreeCashFlow / latest.Revenue * 100m;
        var cashScore = MoifScoring.Scale(cashMargin, FloorFreeCashFlowMarginPercent, FullFreeCashFlowMarginPercent);
        evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "free cash flow {0} is {1}% of revenue, scoring {2}",
            MoifScoring.Format(latest.FreeCashFlow),
            MoifScoring.Format(cashMargin),
            MoifScoring.Format(cashScore)));

        decimal? valuationScore = null;
        if (context.Market is { PERatio: > 0m } market)
        {
            valuationScore = MoifScoring.Scale(
                MostExpensiveEarningsMultiple - market.PERatio,
                0m,
                MostExpensiveEarningsMultiple - CheapestEarningsMultiple);
            evidence.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "price-to-earnings {0} scoring {1}",
                MoifScoring.Format(market.PERatio),
                MoifScoring.Format(valuationScore.Value)));
        }
        else
        {
            evidence.Add("no positive price-to-earnings multiple is recorded, so valuation is not scored");
        }

        var score = MoifScoring.WeightedMean(
            (ProfitabilityWeight, profitability),
            (GrowthWeight, growthScore),
            (CashQualityWeight, cashScore),
            (ValuationWeight, valuationScore));

        if (score is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No component of security strength could be computed from the recorded facts.");
        }

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Reported profitability scores {MoifScoring.Format(profitability)}, growth {MoifScoring.Format(growthScore)}, cash conversion {MoifScoring.Format(cashScore)} and valuation {MoifScoring.Format(valuationScore)}; the weighted mean over the recorded components is {MoifScoring.Format(score.Value)}.");

        return MoifSubScore.Available(dimension, score.Value, rationale, evidence);
    }
}

/// <summary>
/// Dimension 3 of the MOIF: <b>Technical Confirmation</b> — is the market confirming the thesis? (PIQ 01,
/// WI-0024).
/// </summary>
/// <remarks>
/// Answered from the recorded daily bars alone: the price against its twenty-bar mean, its twenty-bar return,
/// and whether volume is expanding in the direction the series is already moving. The current price is the
/// latest recorded close — <see cref="MarketStatistics"/> carries no quote instant (WI-0071), so a dimension
/// that claimed a live price would be claiming something the system of record cannot show (DEC-038). Fewer
/// than twenty-one bars is not a short observation, it is no observation: the dimension is unavailable.
/// </remarks>
public static class TechnicalConfirmationScorer
{
    /// <summary>Weight of the price's position against its moving average.</summary>
    public const decimal TrendWeight = 0.40m;

    /// <summary>Weight of the twenty-bar return.</summary>
    public const decimal MomentumWeight = 0.40m;

    /// <summary>Weight of volume behaviour.</summary>
    public const decimal VolumeWeight = 0.20m;

    /// <summary>Bars a technical observation needs before it means anything.</summary>
    public const int MinimumBars = 21;

    /// <summary>Return band at which the momentum component scores 0 and 100.</summary>
    public const decimal ReturnBandPercent = 10m;

    /// <summary>Volume band at which the volume component scores 0 and 100.</summary>
    public const decimal VolumeBandRatio = 0.30m;

    /// <summary>Scores the dimension from the recorded bar series.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.TechnicalConfirmation;
        var bars = context.OrderedBars.ToArray();

        if (bars.Length < MinimumBars)
        {
            return MoifSubScore.Unavailable(
                dimension,
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Only {bars.Length} recorded bar(s) exist; a trend, a twenty-bar return and a volume comparison need at least {MinimumBars}."));
        }

        var closes = bars.Select(bar => bar.Close).ToArray();
        var last = closes[^1];
        var averageOfTwenty = closes[^20..].Average();
        if (averageOfTwenty <= 0m || closes[^MinimumBars] <= 0m)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The recorded series contains a non-positive close, so its averages and returns are not computable.");
        }

        var trendRatio = last / averageOfTwenty - 1m;
        var trendScore = MoifScoring.Scale(trendRatio * 100m, -ReturnBandPercent, ReturnBandPercent);

        var momentum = (last / closes[^MinimumBars] - 1m) * 100m;
        var momentumScore = MoifScoring.Scale(momentum, -ReturnBandPercent, ReturnBandPercent);

        var recentVolume = bars[^5..].Average(bar => (decimal)bar.Volume);
        var averageVolume = bars[^20..].Average(bar => (decimal)bar.Volume);
        decimal volumeScore;
        decimal volumeRatio;
        if (averageVolume <= 0m)
        {
            volumeRatio = 0m;
            volumeScore = 50m;
        }
        else
        {
            volumeRatio = recentVolume / averageVolume - 1m;
            var raw = MoifScoring.Scale(volumeRatio * 100m, -VolumeBandRatio * 100m, VolumeBandRatio * 100m);

            // Expanding volume confirms a rising series and undermines a falling one, so the same volume ratio
            // means opposite things depending on the direction the series already has.
            volumeScore = momentum > 0m ? raw : 100m - raw;
        }

        var score = MoifScoring.WeightedMean(
            (TrendWeight, trendScore),
            (MomentumWeight, momentumScore),
            (VolumeWeight, volumeScore));

        if (score is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No component of technical confirmation could be computed from the recorded series.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "window {0:yyyy-MM-dd} → {1:yyyy-MM-dd}, {2} bars, latest close {3}",
                bars[0].TradingDate,
                bars[^1].TradingDate,
                bars.Length,
                MoifScoring.Format(last)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "close {0}% against the twenty-bar mean of {1}, scoring {2}",
                MoifScoring.Format(trendRatio * 100m),
                MoifScoring.Format(averageOfTwenty),
                MoifScoring.Format(trendScore)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "twenty-bar return {0}%, scoring {1}",
                MoifScoring.Format(momentum),
                MoifScoring.Format(momentumScore)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "five-bar against twenty-bar volume {0}%, scoring {1}",
                MoifScoring.Format(volumeRatio * 100m),
                MoifScoring.Format(volumeScore)),
        };

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Trend scores {MoifScoring.Format(trendScore)}, momentum {MoifScoring.Format(momentumScore)} and volume confirmation {MoifScoring.Format(volumeScore)}; the weighted mean is {MoifScoring.Format(score.Value)}. The series ends at a recorded close, not a live quote (WI-0071).");

        return MoifSubScore.Available(dimension, score.Value, rationale, evidence);
    }
}

/// <summary>
/// Dimension 4 of the MOIF: <b>Contract Quality</b> — is the instrument attractive? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// One contract represents the chain: the one carrying the most open interest, because that is the contract the
/// market has actually priced. Its annualised premium over the strike, its liquidity (open interest and
/// bid-ask spread) and its delta are scored. A chain with no unexpired, priced contract cannot be judged, and a
/// contract whose delta was never populated is treated as unmeasured rather than as zero.
/// </remarks>
public static class ContractQualityScorer
{
    /// <summary>Weight of the annualised premium over the strike.</summary>
    public const decimal PremiumWeight = 0.40m;

    /// <summary>Weight of contract liquidity.</summary>
    public const decimal LiquidityWeight = 0.30m;

    /// <summary>Weight of how well the delta suits a seller.</summary>
    public const decimal DeltaWeight = 0.30m;

    /// <summary>Annualised premium over the strike at which the premium component scores 100.</summary>
    public const decimal FullAnnualisedPremiumPercent = 30m;

    /// <summary>Open interest at which the depth half of liquidity scores 100.</summary>
    public const decimal FullOpenInterest = 500m;

    /// <summary>Bid-ask spread percentage at which the tightness half of liquidity scores 100.</summary>
    public const decimal TightestSpreadPercent = 5m;

    /// <summary>Spread percentage at which the tightness half of liquidity scores 0.</summary>
    public const decimal WidestSpreadPercent = 25m;

    /// <summary>Absolute delta a seller's contract wants.</summary>
    public const decimal PreferredDelta = 0.30m;

    /// <summary>Distance above <see cref="PreferredDelta"/> at which the delta component scores 0.</summary>
    public const decimal DeltaBand = 0.20m;

    /// <summary>Scores the dimension from the recorded option chain.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.ContractQuality;

        var representative = context.Contracts
            .Where(contract => contract.Strike > 0m && contract.Bid + contract.Ask > 0m
                               && contract.ExpirationDate.Date > context.AsOf.Date)
            .OrderByDescending(contract => contract.OpenInterest)
            .ThenBy(contract => contract.ExpirationDate)
            .ThenBy(contract => contract.ContractId, StringComparer.Ordinal)
            .FirstOrDefault();

        if (representative is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No unexpired option contract with a strike and a premium is recorded, so no instrument can be judged.");
        }

        var daysToExpiry = Math.Max(1m, (decimal)(representative.ExpirationDate.Date - context.AsOf.Date).TotalDays);
        var mid = (representative.Bid + representative.Ask) / 2m;
        var annualisedPremium = mid / representative.Strike * (365m / daysToExpiry) * 100m;
        var premiumScore = MoifScoring.Scale(annualisedPremium, 0m, FullAnnualisedPremiumPercent);

        var spreadPercent = (representative.Ask - representative.Bid) / mid * 100m;
        var depthScore = MoifScoring.Scale(representative.OpenInterest, 0m, FullOpenInterest);
        var tightnessScore = MoifScoring.Scale(WidestSpreadPercent - spreadPercent, 0m, WidestSpreadPercent - TightestSpreadPercent);
        var liquidityScore = MoifScoring.WeightedMean((0.5m, depthScore), (0.5m, tightnessScore));

        decimal? deltaScore = null;
        var absoluteDelta = Math.Abs(representative.Delta);
        if (absoluteDelta > 0m)
        {
            deltaScore = MoifScoring.Scale(PreferredDelta + DeltaBand - absoluteDelta, 0m, DeltaBand);
        }

        var score = MoifScoring.WeightedMean(
            (PremiumWeight, premiumScore),
            (LiquidityWeight, liquidityScore),
            (DeltaWeight, deltaScore));

        if (score is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No component of contract quality could be computed from the recorded chain.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "representative contract {0}: {1} strike {2}, expires {3:yyyy-MM-dd}, open interest {4}, mid premium {5}",
                representative.ContractId,
                representative.OptionType,
                MoifScoring.Format(representative.Strike),
                representative.ExpirationDate,
                representative.OpenInterest,
                MoifScoring.Format(mid)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "annualised premium over the strike {0}% in {1} day(s), scoring {2}",
                MoifScoring.Format(annualisedPremium),
                MoifScoring.Format(daysToExpiry),
                MoifScoring.Format(premiumScore)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "bid-ask spread {0}% and open interest depth scoring {1} and {2}, liquidity {3}",
                MoifScoring.Format(spreadPercent),
                MoifScoring.Format(tightnessScore),
                MoifScoring.Format(depthScore),
                MoifScoring.Format(liquidityScore)),
            deltaScore is null ? DescribeMissingDelta() : DescribeDelta(absoluteDelta, deltaScore.Value),
        };

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"The most liquid recorded contract pays {MoifScoring.Format(annualisedPremium)}% annualised over its strike (score {MoifScoring.Format(premiumScore)}), is {MoifScoring.Format(liquidityScore)} on liquidity and {MoifScoring.Format(deltaScore)} on delta fit; the weighted mean is {MoifScoring.Format(score.Value)}.");

        return MoifSubScore.Available(dimension, score.Value, rationale, evidence);
    }

    private static string DescribeMissingDelta() =>
        "no delta is recorded, so the delta component is not scored";

    private static string DescribeDelta(decimal absoluteDelta, decimal deltaScore) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, "absolute delta {0} scoring {1}",
            MoifScoring.Format(absoluteDelta),
            MoifScoring.Format(deltaScore));
}

/// <summary>
/// Dimension 5 of the MOIF: <b>Risk/Reward Analysis</b> — is the opportunity worthwhile? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// Reward is what the recorded facts say is available — the consensus target when it is above the price,
/// otherwise the recorded fifty-two-week high — and risk is the distance down to the recorded fifty-two-week
/// low. A reward-to-risk ratio of 3:1 scores 100. When the recorded range contradicts the recorded price (the
/// price is at or below the fifty-two-week low) there is no measured downside and the ratio is undefined rather
/// than perfect.
/// </remarks>
public static class RiskRewardScorer
{
    /// <summary>Reward-to-risk ratio that scores 100.</summary>
    public const decimal FullRewardToRiskRatio = 3m;

    /// <summary>Scores the dimension from the recorded range and target.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.RiskReward;
        var market = context.Market;

        if (market is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No market snapshot is recorded, so neither the reward nor the downside is defined.");
        }

        var price = context.LastRecordedPrice;
        if (price is null or <= 0m)
        {
            return MoifSubScore.Unavailable(dimension, "No positive price is recorded, so reward and risk cannot be measured.");
        }

        if (market.YearLow <= 0m || market.YearLow >= price.Value)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The recorded fifty-two-week low is not below the recorded price, so no measured downside exists and the ratio would be undefined.");
        }

        var reward = market.TargetPrice > price.Value
            ? market.TargetPrice - price.Value
            : Math.Max(0m, market.YearHigh - price.Value);
        var risk = price.Value - market.YearLow;
        var ratio = risk > 0m ? reward / risk : 0m;
        var score = MoifScoring.Scale(ratio, 0m, FullRewardToRiskRatio);

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "price {0}, reward {1} ({2}), downside {3} to the 52-week low of {4}",
                MoifScoring.Format(price.Value),
                MoifScoring.Format(reward),
                market.TargetPrice > price.Value ? "consensus target" : "52-week high",
                MoifScoring.Format(risk),
                MoifScoring.Format(market.YearLow)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "reward-to-risk ratio {0}:1 scoring {1} against the {2}:1 band",
                MoifScoring.Format(ratio),
                MoifScoring.Format(score),
                MoifScoring.Format(FullRewardToRiskRatio)),
        };

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Recorded reward is {MoifScoring.Format(reward)} against a measured downside of {MoifScoring.Format(risk)}, a {MoifScoring.Format(ratio)}:1 ratio scoring {MoifScoring.Format(score)}.");

        return MoifSubScore.Available(dimension, score, rationale, evidence);
    }
}

/// <summary>
/// Dimension 6 of the MOIF: <b>Historical Analogue Analysis</b> — has this worked before? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// The analogue is the opportunity against itself: past sessions in the same recorded series whose drawdown
/// from their sixty-bar high was within two percentage points of today's. The dimension reports the share of
/// those analogues whose next twenty sessions were positive and their mean forward return — what the recorded
/// history says happened next, never what it is expected to do. Fewer than three analogues is no evidence, so
/// the dimension is unavailable rather than neutral.
/// </remarks>
public static class HistoricalAnalogueScorer
{
    /// <summary>Window over which the analogue's drawdown is measured.</summary>
    public const int DrawdownWindowBars = 60;

    /// <summary>Sessions the analogue is followed forward.</summary>
    public const int ForwardWindowBars = 20;

    /// <summary>Analogue states that make the dimension worth scoring at all.</summary>
    public const int MinimumAnalogues = 3;

    /// <summary>How close, in percentage points, a drawdown must be to count as the same setup.</summary>
    public const decimal DrawdownTolerancePoints = 2m;

    /// <summary>Mean forward return at which the magnitude half of the score spans 0–100.</summary>
    public const decimal ForwardReturnBandPercent = 10m;

    /// <summary>Scores the dimension from the recorded bar series.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.HistoricalAnalogue;
        var bars = context.OrderedBars;
        var minimumBars = DrawdownWindowBars + ForwardWindowBars;

        if (bars.Count < minimumBars)
        {
            return MoifSubScore.Unavailable(
                dimension,
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"The recorded series holds {bars.Count} bar(s); an analogue with a twenty-session outcome needs at least {minimumBars}."));
        }

        var closes = bars.Select(bar => bar.Close).ToArray();
        if (closes.Any(close => close <= 0m))
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The recorded series contains a non-positive close, so drawdowns and forward returns are not computable.");
        }

        var currentDrawdown = Drawdown(closes, closes.Length - 1) * 100m;
        var forwardReturns = new List<decimal>();

        for (var index = DrawdownWindowBars - 1; index <= closes.Length - 1 - ForwardWindowBars; index++)
        {
            var drawdown = Drawdown(closes, index) * 100m;
            if (Math.Abs(drawdown - currentDrawdown) > DrawdownTolerancePoints)
            {
                continue;
            }

            forwardReturns.Add((closes[index + ForwardWindowBars] / closes[index] - 1m) * 100m);
        }

        if (forwardReturns.Count < MinimumAnalogues)
        {
            return MoifSubScore.Unavailable(
                dimension,
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Only {forwardReturns.Count} recorded session(s) share the current drawdown of {MoifScoring.Format(currentDrawdown)}%; at least {MinimumAnalogues} are needed before a pattern can be claimed."));
        }

        var positiveShare = (decimal)forwardReturns.Count(value => value > 0m) / forwardReturns.Count;
        var meanForwardReturn = forwardReturns.Average();
        var shareScore = positiveShare * 100m;
        var magnitudeScore = MoifScoring.Scale(meanForwardReturn, -ForwardReturnBandPercent, ForwardReturnBandPercent);
        var score = MoifScoring.WeightedMean((0.5m, shareScore), (0.5m, magnitudeScore));

        if (score is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No analogue component could be computed from the recorded series.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "current drawdown from the sixty-bar high {0}%, {1} analogue session(s) within {2} points",
                MoifScoring.Format(currentDrawdown),
                forwardReturns.Count,
                MoifScoring.Format(DrawdownTolerancePoints)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}% of analogues were positive twenty sessions later, scoring {1}",
                MoifScoring.Format(positiveShare * 100m),
                MoifScoring.Format(shareScore)),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "mean forward return {0}%, scoring {1}",
                MoifScoring.Format(meanForwardReturn),
                MoifScoring.Format(magnitudeScore)),
        };

        var rationale = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{forwardReturns.Count} recorded sessions shared the current {MoifScoring.Format(currentDrawdown)}% drawdown; {MoifScoring.Format(positiveShare * 100m)}% were higher twenty sessions later and the mean forward return was {MoifScoring.Format(meanForwardReturn)}%, giving {MoifScoring.Format(score.Value)}. This is what the recorded series did, not a forecast.");

        return MoifSubScore.Available(dimension, score.Value, rationale, evidence);
    }

    private static decimal Drawdown(IReadOnlyList<decimal> closes, int index)
    {
        var from = Math.Max(0, index - DrawdownWindowBars + 1);
        var highest = closes[from];
        for (var cursor = from + 1; cursor <= index; cursor++)
        {
            highest = Math.Max(highest, closes[cursor]);
        }

        return closes[index] / highest - 1m;
    }
}

/// <summary>
/// Dimension 7 of the MOIF: <b>Thesis Integrity</b> — are the assumptions still valid? (PIQ 01, WI-0024).
/// </summary>
/// <remarks>
/// This dimension <em>is</em> the recorded thesis health, not a second opinion about it: it delegates to
/// <see cref="ThesisHealthCalculator"/>, the one function that defines what health means (DEC-037). Two health
/// numbers for one thesis is the failure this rule exists to prevent.
/// </remarks>
public static class ThesisIntegrityScorer
{
    /// <summary>Scores the dimension from the thesis's recorded assumptions.</summary>
    /// <param name="context">Recorded facts the dimension may read.</param>
    /// <returns>The sub-score, or an unavailable result naming what was missing.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public static MoifSubScore Score(MoifScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        const MoifDimension dimension = MoifDimension.ThesisIntegrity;

        if (context.Thesis is null)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "No investment thesis is recorded for the opportunity, so no assumption can be holding.");
        }

        var health = ThesisHealthCalculator.Compute(context.Thesis.Assumptions);
        if (!health.IsAssessable)
        {
            return MoifSubScore.Unavailable(
                dimension,
                "The thesis records no assumption, so thesis integrity has no evidence; the health calculator reports it as not assessable.");
        }

        var evidence = new List<string>
        {
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} assumption(s): {1} validated, {2} challenged, {3} contradicted, {4} unverified",
                health.AssumptionCount,
                health.ValidatedCount,
                health.ChallengedCount,
                health.ContradictedCount,
                health.UnverifiedCount),
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "health score {0:0.##}, review {1}, evidence {2}",
                health.Score,
                health.RequiresHumanReview ? "required" : "not required",
                health.EvidenceFingerprint),
        };

        return MoifSubScore.Available(dimension, health.Score, health.Rationale, evidence);
    }
}
