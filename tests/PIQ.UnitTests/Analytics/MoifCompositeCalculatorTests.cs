using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins the composite intelligence calculation (WI-0025): the aggregation weights, the renormalisation over the
/// dimensions that had evidence, the four companion scores, and the evidence fingerprint that makes a recomputation
/// distinguishable from a change in the facts.
/// </summary>
public sealed class MoifCompositeCalculatorTests
{
    private static readonly DateTime AsOf = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Composite_AggregatesTheDimensionsThatHadEvidence()
    {
        var result = MoifCompositeCalculator.Compute(MarketOnly());

        // MarketStructure 56 at weight 0.10 and RiskReward 16.67 at weight 0.15 renormalise to 32.4 — the five
        // dimensions nobody recorded contribute nothing, including their weights.
        Assert.True(result.IsAssessable);
        Assert.Equal(32.4m, result.OpportunityScore);
        Assert.Equal(2, result.Scorecard.AvailableCount);
    }

    [Fact]
    public void Composite_ReportsTheFourCompanionScoresSeparately()
    {
        var result = MoifCompositeCalculator.Compute(MarketOnly());

        // Evidence depth: 2 of 7 dimensions scoreable (28.57) at weight 0.35, everything else zero — confidence 10.
        Assert.Equal(10m, result.ConfidenceScore);

        // Stability: a market snapshot records no dispersion and no event, so the environment cannot be measured.
        Assert.Equal(0m, result.PredictabilityScore);

        // Downside: 20 % above the recorded low scores 60 on distance, beta 1 scores 11.76, weighted over their 0.35.
        Assert.Equal(39.33m, result.RiskScore);

        // Nothing has moved this opportunity yet: sensitivity reads zero.
        Assert.Equal(0m, result.EventSensitivityScore);
        Assert.Null(result.ThesisHealthScore);
    }

    [Fact]
    public void Composite_WithoutAnyEvidence_IsNotAssessableAndScoresNothing()
    {
        var result = MoifCompositeCalculator.Compute(new MoifScoringContext { AsOf = AsOf });

        Assert.False(result.IsAssessable);
        Assert.Equal(0m, result.OpportunityScore);
        Assert.Equal(0m, result.RiskScore);
        Assert.Equal(0m, result.ConfidenceScore);
        Assert.Equal(0m, result.PredictabilityScore);
        Assert.Equal(0m, result.EventSensitivityScore);
        Assert.Contains(result.Evidence, line => line.Contains("confidence is zero", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Evidence, line => line.Contains("unavailable", StringComparison.Ordinal));
    }

    [Fact]
    public void Composite_CarriesTheThesisHealthItDelegatedTo()
    {
        var context = MarketOnly() with
        {
            Thesis = new InvestmentThesis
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
                        Statement = "Pricing power holds.",
                        ValidationStatus = AssumptionValidationStatus.Unverified,
                        ConfidenceScore = 50m,
                    },
                ],
            },
        };

        var result = MoifCompositeCalculator.Compute(context);

        Assert.Equal(62.5m, result.ThesisHealthScore);

        // (.10 × 56 + .15 × 16.67 + .15 × 62.5) / .40 = 43.69 — the thesis dimension enters with its own weight.
        Assert.Equal(43.69m, result.OpportunityScore);
    }

    [Fact]
    public void Composite_RaisesRiskWhenTheRecordedSeriesHasFallenHarder()
    {
        var flat = MoifCompositeCalculator.Compute(new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics { PreviousClose = 100m, YearLow = 50m, YearHigh = 120m },
            Bars = Series(count: 30, start: 100m, end: 100m),
        });

        var fallen = MoifCompositeCalculator.Compute(new MoifScoringContext
        {
            AsOf = AsOf,
            Market = new MarketStatistics { PreviousClose = 100m, YearLow = 50m, YearHigh = 120m },
            Bars = Series(count: 30, start: 100m, end: 70m),
        });

        Assert.True(fallen.RiskScore > flat.RiskScore, $"expected {fallen.RiskScore} > {flat.RiskScore}");
        Assert.Equal(0m, flat.RiskScore);
    }

    [Fact]
    public void Composite_MeasuresEventSensitivityFromWhatRecordedEventsDid()
    {
        var result = MoifCompositeCalculator.Compute(new MoifScoringContext
        {
            AsOf = AsOf,
            Events =
            [
                new CorporateEvent
                {
                    EventDate = AsOf.AddDays(-10),
                    EventType = "Earnings",
                    Title = "Guidance cut",
                    Summary = "Management lowered full-year revenue guidance.",
                    ImpactClassification = "Strong Negative",
                    ConfidenceImpact = -20m,
                    RiskImpact = -10m,
                    ExpectationImpact = -5m,
                },
            ],
        });

        // Mean recorded movement 11.67 of the 25-point band (46.67) at weight 0.5; one event of the eight that
        // saturate density (12.5) at weight 0.3; no assumption, so fragility is not measured.
        Assert.Equal(33.85m, result.EventSensitivityScore);
    }

    [Fact]
    public void Composite_FingerprintIsStableForTheSameEvidence_AndMovesWhenItChanges()
    {
        var first = MoifCompositeCalculator.Compute(MarketOnly());
        var second = MoifCompositeCalculator.Compute(MarketOnly());

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);

        var changed = MoifCompositeCalculator.Compute(MarketOnly() with
        {
            Market = new MarketStatistics
            {
                PreviousClose = 100m,
                YearLow = 80m,
                YearHigh = 120m,
                TargetPrice = 118m,
                Beta = 1m,
            },
        });

        Assert.NotEqual(first.EvidenceFingerprint, changed.EvidenceFingerprint);
        Assert.NotEqual(first.OpportunityScore, changed.OpportunityScore);
    }

    private static MoifScoringContext MarketOnly() => new()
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

    private static TradeBar[] Series(int count, decimal start, decimal end)
    {
        var bars = new TradeBar[count];
        var step = (end - start) / (count - 1);

        for (var index = 0; index < count; index++)
        {
            var close = start + (step * index);
            bars[index] = new TradeBar
            {
                TradingDate = AsOf.AddDays(-count + index),
                Open = close,
                High = close,
                Low = close,
                Close = close,
                AdjustedClose = close,
                Volume = 1000,
            };
        }

        return bars;
    }
}
