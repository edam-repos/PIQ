using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0029's recalibration arithmetic: the opportunity score moves by a quarter of a negative magnitude and an
/// eighth of a positive one, the calculator's risk and confidence intents are carried across unchanged, an immaterial
/// event moves nothing however large its opposing movements were, and every adjustment is bounded because the
/// magnitude it is derived from is.
/// </summary>
public sealed class EventScoreAdjustmentCalculatorTests
{
    [Fact]
    public void NegativeEvent_MovesTheOpportunityScoreDownByAQuarterOfItsMagnitude()
    {
        var adjustment = EventScoreAdjustmentCalculator.Compute(
            EventImpactClassification.Negative,
            magnitude: 80m,
            riskAdjustment: 20m,
            confidenceAdjustment: -20m);

        Assert.Equal(-20m, adjustment.OpportunityPoints);
        Assert.Equal(20m, adjustment.RiskPoints);
        Assert.Equal(-20m, adjustment.ConfidencePoints);
    }

    [Fact]
    public void PositiveEvent_MovesTheOpportunityScoreUpByAnEighthOfItsMagnitude()
    {
        var adjustment = EventScoreAdjustmentCalculator.Compute(
            EventImpactClassification.Positive,
            magnitude: 80m,
            riskAdjustment: -10m,
            confidenceAdjustment: 10m);

        // Half the negative share: good news is recorded at the size it was measured.
        Assert.Equal(10m, adjustment.OpportunityPoints);
        Assert.Equal(-10m, adjustment.RiskPoints);
        Assert.Equal(10m, adjustment.ConfidencePoints);
    }

    [Theory]
    [InlineData(EventImpactClassification.Neutral, 100)]
    [InlineData(EventImpactClassification.Negative, 0)]
    [InlineData(EventImpactClassification.Positive, 0)]
    [InlineData("Unclassified", 60)]
    public void ImmaterialAssessment_MovesNothing(string classification, int magnitude)
    {
        var adjustment = EventScoreAdjustmentCalculator.Compute(
            classification,
            magnitude,
            riskAdjustment: 15m,
            confidenceAdjustment: -15m);

        Assert.Equal(EventScoreAdjustment.None, adjustment);
        Assert.False(EventScoreAdjustmentCalculator.IsMaterial(classification, magnitude));
    }

    [Fact]
    public void Materiality_NeedsADirectionAndAMeasuredMovement()
    {
        Assert.True(EventScoreAdjustmentCalculator.IsMaterial(EventImpactClassification.StrongNegative, 0.01m));
        Assert.True(EventScoreAdjustmentCalculator.IsMaterial(EventImpactClassification.StrongPositive, 100m));
        Assert.False(EventScoreAdjustmentCalculator.IsMaterial(EventImpactClassification.Neutral, 100m));
        Assert.False(EventScoreAdjustmentCalculator.IsMaterial(EventImpactClassification.Negative, 0m));
        Assert.False(EventScoreAdjustmentCalculator.IsMaterial(null, 50m));
        Assert.False(EventScoreAdjustmentCalculator.IsMaterial("Unclassified", 50m));
    }

    [Fact]
    public void EveryAdjustment_IsBoundedByTheMaterialBand()
    {
        // Magnitude is clamped to 0-100 before it reaches this type, so the bounds are a quarter and an eighth of 100.
        var mostNegative = EventScoreAdjustmentCalculator.Compute(
            EventImpactClassification.StrongNegative,
            magnitude: 100m,
            riskAdjustment: 25m,
            confidenceAdjustment: -25m);
        var mostPositive = EventScoreAdjustmentCalculator.Compute(
            EventImpactClassification.StrongPositive,
            magnitude: 100m,
            riskAdjustment: -12.5m,
            confidenceAdjustment: 12.5m);

        Assert.Equal(4m, EventScoreAdjustmentCalculator.NegativeOpportunityDivisor);
        Assert.Equal(8m, EventScoreAdjustmentCalculator.PositiveOpportunityDivisor);
        Assert.Equal(-25m, mostNegative.OpportunityPoints);
        Assert.Equal(12.5m, mostPositive.OpportunityPoints);
    }

    [Fact]
    public void FractionalMagnitude_IsRoundedToTwoDecimalsAwayFromZero()
    {
        // A ten-point movement is magnitude 40, whose quarter is exactly 10; a three-point movement is 12 and its
        // quarter 3. The rounding case is the odd magnitude that does not divide evenly.
        var adjustment = EventScoreAdjustmentCalculator.Compute(
            EventImpactClassification.Negative,
            magnitude: 33.33m,
            riskAdjustment: 8.33m,
            confidenceAdjustment: -8.33m);

        Assert.Equal(-8.33m, adjustment.OpportunityPoints);
        Assert.Equal(8.33m, adjustment.RiskPoints);
        Assert.Equal(-8.33m, adjustment.ConfidencePoints);
    }

    [Fact]
    public void CalculatorAssessment_FeedsTheArithmeticWithoutTranslation()
    {
        // The end-to-end shape of step 3: the calculator's own output is the only input to the recalibration points.
        var assessment = EventImpactCalculator.Assess(
            new EventImpactSignal(
                "Regulatory",
                "Export licence denied for the data-centre accelerator line",
                "The regulator refused the export licence, capping shipments into the region.",
                EventImpactClassification.Negative,
                ConfidenceImpact: -20m,
                RiskImpact: 20m,
                ExpectationImpact: -10m),
            []);

        var adjustment = EventScoreAdjustmentCalculator.Compute(
            assessment.Classification,
            assessment.Magnitude,
            assessment.RiskAdjustment,
            assessment.ConfidenceAdjustment);

        Assert.Equal(80m, assessment.Magnitude);
        Assert.True(assessment.RequiresNotification);
        Assert.Equal(-20m, adjustment.OpportunityPoints);
        Assert.Equal(20m, adjustment.RiskPoints);
        Assert.Equal(-20m, adjustment.ConfidencePoints);
    }
}
