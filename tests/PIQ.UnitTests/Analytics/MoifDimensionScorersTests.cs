using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins the seven MOIF dimensions (WI-0024): what each one reads, the arithmetic it applies, and — at least as
/// important — that a dimension with no recorded evidence reports itself unavailable instead of scoring zero.
/// </summary>
public sealed class MoifDimensionScorersTests
{
    private static readonly DateTime AsOf = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MarketStructure_ScoresRangeTargetAndVolatility()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics
            {
                PreviousClose = 100m,
                YearLow = 80m,
                YearHigh = 120m,
                TargetPrice = 110m,
                Beta = 1m,
            },
        };

        var result = MarketStructureScorer.Score(context);

        // range position 50 % up the range scores 50; 10 % upside in the 0–25 band scores 40; beta 1 scores 100.
        Assert.True(result.IsAvailable);
        Assert.Equal(56m, result.Score);
        Assert.Equal(4, result.Evidence.Count);
    }

    [Fact]
    public void MarketStructure_WithoutAMarketSnapshot_IsUnavailable()
    {
        var result = MarketStructureScorer.Score(new MoifScoringContext { AsOf = AsOf });

        Assert.False(result.IsAvailable);
        Assert.Contains("market snapshot", result.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SecurityStrength_ScoresProfitabilityGrowthCashAndValuation()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics { PreviousClose = 100m, PERatio = 20m },
            Financials =
            [
                new FinancialPeriod
                {
                    PeriodEndDate = new DateTime(2025, 9, 30, 0, 0, 0, DateTimeKind.Utc),
                    Revenue = 1000m,
                    GrossMarginPercent = 40m,
                    NetIncome = 100m,
                    NetIncomeMarginPercent = 10m,
                    FreeCashFlow = 100m,
                },
                new FinancialPeriod
                {
                    PeriodEndDate = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
                    Revenue = 1250m,
                    GrossMarginPercent = 45m,
                    NetIncome = 150m,
                    NetIncomeMarginPercent = 12m,
                    FreeCashFlow = 150m,
                },
            ],
        };

        var result = SecurityStrengthScorer.Score(context);

        // profitability (90 + 60)/2 = 75; growth 25 % scores 100; cash margin 12 % scores 56.67; PE 20 scores 80.
        Assert.True(result.IsAvailable);
        Assert.Equal(79.58m, result.Score);
    }

    [Fact]
    public void SecurityStrength_WithoutReportedPeriods_IsUnavailable()
    {
        var result = SecurityStrengthScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics { PreviousClose = 100m },
        });

        Assert.False(result.IsAvailable);
        Assert.Contains("financial period", result.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TechnicalConfirmation_ScoresTrendMomentumAndVolume()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Bars = RisingBars(count: 25, start: 100m),
        };

        var result = TechnicalConfirmationScorer.Score(context);

        // close 124 against the twenty-bar mean of 114.5 scores 91.48; the twenty-bar return of 19.23 % saturates at
        // 100; flat volume scores 50 and the rising series keeps it.
        Assert.True(result.IsAvailable);
        Assert.Equal(86.59m, result.Score);
    }

    [Fact]
    public void TechnicalConfirmation_WithTooShortASeries_IsUnavailable()
    {
        var result = TechnicalConfirmationScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Bars = RisingBars(count: 20, start: 100m),
        });

        Assert.False(result.IsAvailable);
        Assert.Contains("20 recorded bar", result.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void ContractQuality_ScoresPremiumLiquidityAndDelta()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Contracts =
            [
                new OptionContract
                {
                    ContractId = "C1",
                    OptionType = "Call",
                    Strike = 100m,
                    ExpirationDate = AsOf.AddDays(29),
                    Bid = 1.9m,
                    Ask = 2.1m,
                    OpenInterest = 500,
                    Delta = 0.30m,
                    ImpliedVolatility = 0.32m,
                },
            ],
        };

        var result = ContractQualityScorer.Score(context);

        // 2.00 premium over a 100 strike in 29 days is 25.17 % annualised (83.91); liquidity (100 depth, 75 tightness)
        // is 87.5; a 0.30 delta is the preferred one and scores 100.
        Assert.True(result.IsAvailable);
        Assert.Equal(89.81m, result.Score);
    }

    [Fact]
    public void ContractQuality_PrefersTheMostLiquidContract_AndReportsUnavailabilityWithoutOne()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Contracts =
            [
                new OptionContract
                {
                    ContractId = "ILLIQUID",
                    OptionType = "Call",
                    Strike = 100m,
                    ExpirationDate = AsOf.AddDays(10),
                    Bid = 5m,
                    Ask = 5.2m,
                    OpenInterest = 1,
                    Delta = 0.30m,
                },
                new OptionContract
                {
                    ContractId = "DEEP",
                    OptionType = "Call",
                    Strike = 100m,
                    ExpirationDate = AsOf.AddDays(30),
                    Bid = 1.9m,
                    Ask = 2.1m,
                    OpenInterest = 4000,
                    Delta = 0.30m,
                },
            ],
        };

        var result = ContractQualityScorer.Score(context);

        Assert.True(result.IsAvailable);
        Assert.Contains(result.Evidence, line => line.Contains("DEEP", StringComparison.Ordinal));

        var expired = ContractQualityScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Contracts =
            [
                new OptionContract
                {
                    ContractId = "OLD",
                    OptionType = "Call",
                    Strike = 100m,
                    ExpirationDate = AsOf.AddDays(-1),
                    Bid = 1.9m,
                    Ask = 2.1m,
                    OpenInterest = 100,
                },
            ],
        });

        Assert.False(expired.IsAvailable);
    }

    [Fact]
    public void RiskReward_ScoresTheRecordedRatio()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics
            {
                PreviousClose = 100m,
                YearLow = 80m,
                YearHigh = 130m,
                TargetPrice = 130m,
            },
        };

        var result = RiskRewardScorer.Score(context);

        // 30 of recorded reward against 20 of measured downside is 1.5:1, half of the 3:1 band.
        Assert.True(result.IsAvailable);
        Assert.Equal(50m, result.Score);
    }

    [Fact]
    public void RiskReward_WithoutMeasuredDownside_IsUnavailable()
    {
        var result = RiskRewardScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics
            {
                PreviousClose = 70m,
                YearLow = 80m,
                YearHigh = 130m,
                TargetPrice = 130m,
            },
        });

        Assert.False(result.IsAvailable);
        Assert.Contains("downside", result.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HistoricalAnalogue_ReportsHowSimilarRecordedSetupsResolved()
    {
        var context = new MoifScoringContext
        {
            AsOf = AsOf,
            Bars = AnalogueBars(),
        };

        var result = HistoricalAnalogueScorer.Score(context);

        // 32 recorded sessions share today's drawdown of 0 %; none of them was higher twenty sessions later and the
        // mean forward return was -3.125 %, which scores 0 on the share half and 34.38 on the magnitude half.
        Assert.True(result.IsAvailable);
        Assert.Equal(17.19m, result.Score);
        Assert.Contains(result.Evidence, line => line.Contains("32 analogue", StringComparison.Ordinal));
    }

    [Fact]
    public void HistoricalAnalogue_WithoutEnoughAnalogues_IsUnavailable()
    {
        var result = HistoricalAnalogueScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Bars = DecliningBars(count: 80, start: 100m, step: 0.5m),
        });

        Assert.False(result.IsAvailable);
        Assert.Contains("at least 3", result.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void ThesisIntegrity_DelegatesToTheOneHealthDefinition()
    {
        var thesis = new InvestmentThesis
        {
            ThesisId = Guid.NewGuid(),
            Assumptions =
            [
                new Assumption
                {
                    AssumptionId = Guid.NewGuid(),
                    Statement = "Data-centre demand compounds.",
                    ValidationStatus = AssumptionValidationStatus.Validated,
                    ConfidenceScore = 100m,
                },
                new Assumption
                {
                    AssumptionId = Guid.NewGuid(),
                    Statement = "Pricing power holds through 2027.",
                    ValidationStatus = AssumptionValidationStatus.Unverified,
                    ConfidenceScore = 50m,
                },
            ],
        };

        var result = ThesisIntegrityScorer.Score(new MoifScoringContext { AsOf = AsOf, Thesis = thesis });

        // (100 × 1.0 + 50 × 0.5) / 2 — the same number ThesisHealthCalculator records, not a second opinion.
        Assert.True(result.IsAvailable);
        Assert.Equal(62.5m, result.Score);
    }

    [Fact]
    public void ThesisIntegrity_WithoutAssumptions_IsUnavailableRatherThanZero()
    {
        var result = ThesisIntegrityScorer.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Thesis = new InvestmentThesis { ThesisId = Guid.NewGuid() },
        });

        Assert.False(result.IsAvailable);
        Assert.Contains("no assumption", result.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scorecard_ReportsWhichDimensionsTheEvidenceCouldScore()
    {
        var scorecard = MoifScoringEngine.Score(new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics
            {
                PreviousClose = 100m,
                YearLow = 80m,
                YearHigh = 120m,
                TargetPrice = 110m,
                Beta = 1m,
            },
        });

        Assert.Equal(2, scorecard.AvailableCount);
        Assert.False(scorecard.SecurityStrength.IsAvailable);
        Assert.Equal(MoifDimension.MarketStructure, scorecard[MoifDimension.MarketStructure].Dimension);
        Assert.Single(scorecard.All, subScore => subScore.Dimension == MoifDimension.ThesisIntegrity);
    }

    private static TradeBar[] RisingBars(int count, decimal start)
    {
        var bars = new TradeBar[count];
        for (var index = 0; index < count; index++)
        {
            bars[index] = Bar(AsOf.AddDays(-count + index), start + index);
        }

        return bars;
    }

    private static TradeBar[] DecliningBars(int count, decimal start, decimal step)
    {
        var bars = new TradeBar[count];
        for (var index = 0; index < count; index++)
        {
            bars[index] = Bar(AsOf.AddDays(-count + index), start - (index * step));
        }

        return bars;
    }

    /// <summary>
    /// A 120-session series whose last sixty sessions peak at 100: twenty-two earlier sessions share today's zero
    /// drawdown, and ten of them saw a further ten percent fall over the following twenty sessions.
    /// </summary>
    private static TradeBar[] AnalogueBars()
    {
        var closes = new decimal[120];
        Array.Fill(closes, 100m);
        for (var index = 81; index <= 89; index++)
        {
            closes[index] = 90m;
        }

        for (var index = 100; index <= 104; index++)
        {
            closes[index] = 90m;
        }

        var bars = new TradeBar[closes.Length];
        for (var index = 0; index < closes.Length; index++)
        {
            bars[index] = Bar(AsOf.AddDays(-closes.Length + index), closes[index]);
        }

        return bars;
    }

    private static TradeBar Bar(DateTime date, decimal close, long volume = 1000) =>
        new()
        {
            TradingDate = date,
            Open = close,
            High = close,
            Low = close,
            Close = close,
            AdjustedClose = close,
            Volume = volume,
        };
}
