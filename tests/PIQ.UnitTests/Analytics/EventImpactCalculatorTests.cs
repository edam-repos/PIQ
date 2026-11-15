using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0029's acceptance criteria for event impact: the recorded classification is never silently re-decided,
/// the magnitude is measured against one named material band, a material negative event is notified rather than only
/// recorded, and the score adjustments are bounded, signed and derived from that same magnitude.
/// </summary>
public sealed class EventImpactCalculatorTests
{
    [Fact]
    public void ImpactVocabulary_AgreesWithTheCatalystVocabulary()
    {
        Assert.Equal(CatalystImpact.All, EventImpactClassification.All);

        foreach (var value in CatalystImpact.All)
        {
            Assert.True(EventImpactClassification.IsKnown(value));
        }

        Assert.False(EventImpactClassification.IsKnown("Unclassified"));
        Assert.False(EventImpactClassification.IsKnown(string.Empty));
        Assert.False(EventImpactClassification.IsKnown(null));

        Assert.True(EventImpactClassification.IsNegative(EventImpactClassification.Negative));
        Assert.True(EventImpactClassification.IsNegative(EventImpactClassification.StrongNegative));
        Assert.False(EventImpactClassification.IsNegative(EventImpactClassification.Neutral));
        Assert.True(EventImpactClassification.IsPositive(EventImpactClassification.Positive));
        Assert.True(EventImpactClassification.IsPositive(EventImpactClassification.StrongPositive));
        Assert.False(EventImpactClassification.IsPositive(EventImpactClassification.Neutral));
    }

    [Fact]
    public void FullMaterialBandMovement_IsMagnitudeOneHundred()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Negative, confidenceImpact: -25m),
            []);

        Assert.Equal(25m, EventImpactCalculator.MaterialBandPoints);
        Assert.Equal(100m, assessment.Magnitude);
        Assert.Equal(EventImpactClassification.Negative, assessment.Classification);
        Assert.True(assessment.RequiresNotification);
    }

    [Fact]
    public void NoRecordedMovement_IsMagnitudeZero()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Neutral, confidenceImpact: 0m),
            []);

        Assert.Equal(0m, assessment.Magnitude);
        Assert.Equal(EventImpactClassification.Neutral, assessment.Classification);
        Assert.Equal(0m, assessment.RiskAdjustment);
        Assert.Equal(0m, assessment.ConfidenceAdjustment);
        Assert.False(assessment.RequiresNotification);
    }

    [Fact]
    public void NegativeEventAtTheNotificationThreshold_RequiresNotification()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Negative, confidenceImpact: -10m),
            []);

        Assert.Equal(40m, EventImpactCalculator.NotificationThreshold);
        Assert.Equal(40m, assessment.Magnitude);
        Assert.True(assessment.RequiresNotification);
        Assert.Contains("Notification required", assessment.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void PositiveEventAtTheNotificationThreshold_DoesNotRequireNotification()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Positive, confidenceImpact: 10m),
            []);

        Assert.Equal(40m, assessment.Magnitude);
        Assert.Equal(EventImpactClassification.Positive, assessment.Classification);
        Assert.False(assessment.RequiresNotification);
    }

    [Fact]
    public void NegativeEventBelowTheThreshold_IsRecordedWithoutNotification()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Negative, confidenceImpact: -5m),
            []);

        Assert.Equal(20m, assessment.Magnitude);
        Assert.True(EventImpactClassification.IsNegative(assessment.Classification));
        Assert.False(assessment.RequiresNotification);
        Assert.Contains("No notification is required", assessment.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void RecordedClassification_IsPreservedEvenWhenTheMovementPointsTheOtherWay()
    {
        // The analyst recorded Positive, but every measured impact is negative. The recorded decision wins.
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Positive, confidenceImpact: -25m, riskImpact: -25m),
            []);

        Assert.Equal(EventImpactClassification.Positive, assessment.Classification);
        Assert.Equal(100m, assessment.Magnitude);
        Assert.False(assessment.RequiresNotification);
    }

    [Fact]
    public void UnknownRecordedClassification_IsDerivedFromTheSignOfTheMovement()
    {
        var positive = EventImpactCalculator.Assess(Signal("Unclassified", confidenceImpact: 10m), []);
        var negative = EventImpactCalculator.Assess(Signal("Unclassified", confidenceImpact: 0m, riskImpact: -10m), []);
        var neutral = EventImpactCalculator.Assess(Signal(string.Empty, confidenceImpact: 0m), []);

        Assert.Equal(EventImpactClassification.Positive, positive.Classification);
        Assert.Equal(EventImpactClassification.Negative, negative.Classification);
        Assert.Equal(EventImpactClassification.Neutral, neutral.Classification);
        Assert.True(negative.RequiresNotification);
    }

    [Fact]
    public void DerivedClassification_UpgradesToStrongAtSeventyFiveMagnitude()
    {
        var weakPositive = EventImpactCalculator.Assess(Signal("Unclassified", confidenceImpact: 18m), []);
        var strongPositive = EventImpactCalculator.Assess(Signal("Unclassified", confidenceImpact: 18.75m), []);
        var strongNegative = EventImpactCalculator.Assess(Signal("Unclassified", confidenceImpact: -18.75m), []);

        Assert.Equal(72m, weakPositive.Magnitude);
        Assert.Equal(EventImpactClassification.Positive, weakPositive.Classification);

        Assert.Equal(75m, strongPositive.Magnitude);
        Assert.Equal(EventImpactClassification.StrongPositive, strongPositive.Classification);

        Assert.Equal(75m, strongNegative.Magnitude);
        Assert.Equal(EventImpactClassification.StrongNegative, strongNegative.Classification);
        Assert.True(strongNegative.RequiresNotification);
    }

    [Fact]
    public void NeutralMovement_IsNotUpgradedToStrong()
    {
        // +25 and -25 cancel: the magnitude is 100 but nothing was decided, so the classification stays Neutral.
        var assessment = EventImpactCalculator.Assess(
            Signal("Unclassified", confidenceImpact: 25m, riskImpact: -25m),
            []);

        Assert.Equal(100m, assessment.Magnitude);
        Assert.Equal(EventImpactClassification.Neutral, assessment.Classification);
        Assert.False(assessment.RequiresNotification);
    }

    [Fact]
    public void NegativeClassification_RaisesRiskAndCutsConfidenceByAQuarterOfTheMagnitude()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Negative, confidenceImpact: -25m),
            []);

        Assert.Equal(25m, assessment.RiskAdjustment);
        Assert.Equal(-25m, assessment.ConfidenceAdjustment);
    }

    [Fact]
    public void PositiveClassification_LowersRiskAndRaisesConfidenceByAnEighthOfTheMagnitude()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Positive, confidenceImpact: 20m),
            []);

        Assert.Equal(80m, assessment.Magnitude);
        Assert.Equal(-10m, assessment.RiskAdjustment);
        Assert.Equal(10m, assessment.ConfidenceAdjustment);
    }

    [Fact]
    public void NeutralClassification_AdjustsNothingDespiteAMaterialMovement()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(EventImpactClassification.Neutral, confidenceImpact: 10m, riskImpact: -10m),
            []);

        Assert.Equal(40m, assessment.Magnitude);
        Assert.Equal(0m, assessment.RiskAdjustment);
        Assert.Equal(0m, assessment.ConfidenceAdjustment);
    }

    [Fact]
    public void SharedSignificantToken_MarksTheAssumptionImpacted_OrderedByIdentifier()
    {
        var earlier = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var later = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var assessment = EventImpactCalculator.Assess(
            Signal(
                EventImpactClassification.Positive,
                confidenceImpact: 4m,
                title: "Hyperscaler accelerator order",
                summary: "Demand for the accelerator platform expands."),
            [
                MakeAssumption("Hyperscaler capital spending sustains the platform build-out.", later),
                MakeAssumption("Management keeps the dividend policy intact.", Guid.NewGuid()),
                MakeAssumption("The accelerator roadmap slips a quarter.", earlier),
            ]);

        Assert.Equal(new[] { earlier, later }, assessment.ImpactedAssumptionIds);
        Assert.Contains("2 assumption(s) impacted", assessment.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void NoSharedSignificantToken_ReturnsAnEmptyList()
    {
        var assessment = EventImpactCalculator.Assess(
            Signal(
                EventImpactClassification.Negative,
                confidenceImpact: -4m,
                title: "Hyperscaler accelerator order",
                summary: "Demand for the accelerator platform expands."),
            [MakeAssumption("Management keeps the dividend policy intact.")]);

        Assert.Empty(assessment.ImpactedAssumptionIds);
        Assert.Contains("0 assumption(s) impacted", assessment.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void StopwordOnlyOverlap_ReturnsAnEmptyList()
    {
        // The statement shares five words with the event, but every one of them is a stopword.
        var assessment = EventImpactCalculator.Assess(
            Signal(
                EventImpactClassification.Negative,
                confidenceImpact: -4m,
                title: "Dividend suspension",
                summary: "That this will have their there which would be announced."),
            [MakeAssumption("That this will have their there which would be reversed.")]);

        Assert.Empty(assessment.ImpactedAssumptionIds);
    }

    [Fact]
    public void FromCorporateEvent_MapsEveryFactTheRulesRead()
    {
        var signal = EventImpactSignal.FromCorporateEvent(new CorporateEvent
        {
            EventType = "M&A",
            Title = "Acquires a bolt-on rival",
            Summary = "The deal adds adjacent product capability.",
            ImpactClassification = EventImpactClassification.Positive,
            ConfidenceImpact = 4m,
            RiskImpact = -2m,
            ExpectationImpact = 1.5m,
        });

        Assert.Equal("M&A", signal.EventType);
        Assert.Equal("Acquires a bolt-on rival", signal.Title);
        Assert.Equal("The deal adds adjacent product capability.", signal.Summary);
        Assert.Equal(EventImpactClassification.Positive, signal.RecordedClassification);
        Assert.Equal(4m, signal.ConfidenceImpact);
        Assert.Equal(-2m, signal.RiskImpact);
        Assert.Equal(1.5m, signal.ExpectationImpact);
    }

    [Fact]
    public void FromIndustryEvent_MapsEveryFactItRecords_WithNoMeasuredMovement()
    {
        var signal = EventImpactSignal.FromIndustryEvent(new IndustryEvent
        {
            EventType = "Regulatory",
            Title = "Tariff review opens",
            Summary = "The review covers imported components.",
            ImpactClassification = EventImpactClassification.StrongNegative,
        });

        Assert.Equal("Regulatory", signal.EventType);
        Assert.Equal("Tariff review opens", signal.Title);
        Assert.Equal("The review covers imported components.", signal.Summary);
        Assert.Equal(EventImpactClassification.StrongNegative, signal.RecordedClassification);

        // An industry event records no measured movement, so no movement is claimed.
        Assert.Equal(0m, signal.ConfidenceImpact);
        Assert.Equal(0m, signal.RiskImpact);
        Assert.Equal(0m, signal.ExpectationImpact);
    }

    [Fact]
    public void NullArguments_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => EventImpactCalculator.Assess(null!, []));
        Assert.Throws<ArgumentNullException>(
            () => EventImpactCalculator.Assess(Signal(EventImpactClassification.Neutral, 0m), null!));
        Assert.Throws<ArgumentNullException>(() => EventImpactSignal.FromCorporateEvent(null!));
        Assert.Throws<ArgumentNullException>(() => EventImpactSignal.FromIndustryEvent(null!));
    }

    private static EventImpactSignal Signal(
        string recordedClassification,
        decimal confidenceImpact,
        decimal riskImpact = 0m,
        decimal expectationImpact = 0m,
        string title = "Earnings beat",
        string summary = "Margins expand on cost discipline.") =>
        new(
            EventType: "Earnings",
            Title: title,
            Summary: summary,
            RecordedClassification: recordedClassification,
            ConfidenceImpact: confidenceImpact,
            RiskImpact: riskImpact,
            ExpectationImpact: expectationImpact);

    private static Assumption MakeAssumption(string statement, Guid? assumptionId = null) =>
        new()
        {
            AssumptionId = assumptionId ?? Guid.NewGuid(),
            Statement = statement,
            ValidationStatus = AssumptionValidationStatus.Unverified,
        };
}
