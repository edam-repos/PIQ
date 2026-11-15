using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0023's acceptance criteria: contradiction degrades the score and flags the thesis for human review,
/// validated evidence raises it, and the score is reproducible from the evidence it names.
/// </summary>
public sealed class ThesisHealthCalculatorTests
{
    [Fact]
    public void ValidatedEvidence_ScoresTheMeanConfidence()
    {
        var result = ThesisHealthCalculator.Compute(
        [
            MakeAssumption(AssumptionValidationStatus.Validated, 80m),
            MakeAssumption(AssumptionValidationStatus.Validated, 60m),
        ]);

        Assert.True(result.IsAssessable);
        Assert.Equal(70m, result.Score);
        Assert.Equal(2, result.ValidatedCount);
        Assert.False(result.RequiresHumanReview);
    }

    [Fact]
    public void Contradiction_DegradesTheScoreAndDemandsReview()
    {
        var validated = ThesisHealthCalculator.Compute(
        [
            MakeAssumption(AssumptionValidationStatus.Validated, 90m),
            MakeAssumption(AssumptionValidationStatus.Validated, 90m),
        ]);

        var contradicted = ThesisHealthCalculator.Compute(
        [
            MakeAssumption(AssumptionValidationStatus.Validated, 90m),
            MakeAssumption(AssumptionValidationStatus.Contradicted, 90m),
        ]);

        Assert.True(contradicted.Score < validated.Score);
        Assert.Equal(45m, contradicted.Score);
        Assert.Equal(1, contradicted.ContradictedCount);
        Assert.True(contradicted.RequiresHumanReview);
        Assert.False(validated.RequiresHumanReview);
        Assert.Contains("human review", contradicted.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ChallengedAndUnverifiedEvidence_WeighLessThanValidated()
    {
        var validated = ThesisHealthCalculator.Compute([MakeAssumption(AssumptionValidationStatus.Validated, 100m)]);
        var unverified = ThesisHealthCalculator.Compute([MakeAssumption(AssumptionValidationStatus.Unverified, 100m)]);
        var challenged = ThesisHealthCalculator.Compute([MakeAssumption(AssumptionValidationStatus.Challenged, 100m)]);

        Assert.Equal(100m, validated.Score);
        Assert.Equal(50m, unverified.Score);
        Assert.Equal(30m, challenged.Score);
        Assert.True(challenged.Score < unverified.Score);
        Assert.True(unverified.Score < validated.Score);
    }

    [Fact]
    public void ScoreBelowTheThreshold_DemandsReviewWithoutContradiction()
    {
        var result = ThesisHealthCalculator.Compute(
        [
            MakeAssumption(AssumptionValidationStatus.Unverified, 60m),
            MakeAssumption(AssumptionValidationStatus.Unverified, 60m),
        ]);

        Assert.Equal(30m, result.Score);
        Assert.Equal(0, result.ContradictedCount);
        Assert.True(result.RequiresHumanReview);
    }

    [Fact]
    public void NoAssumptions_IsNotAssessable()
    {
        var result = ThesisHealthCalculator.Compute([]);

        Assert.False(result.IsAssessable);
        Assert.Equal(0, result.AssumptionCount);
        Assert.False(result.RequiresHumanReview);
        Assert.False(string.IsNullOrWhiteSpace(result.EvidenceFingerprint));
    }

    [Fact]
    public void ConfidenceOutsideTheRange_IsClampedRatherThanSkewingTheScore()
    {
        var result = ThesisHealthCalculator.Compute(
        [
            MakeAssumption(AssumptionValidationStatus.Validated, 400m),
            MakeAssumption(AssumptionValidationStatus.Validated, -50m),
        ]);

        Assert.Equal(50m, result.Score);
    }

    [Fact]
    public void EvidenceFingerprint_IsStableForTheSameEvidence_AndChangesWithIt()
    {
        var assumptionId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var first = ThesisHealthCalculator.Compute([MakeAssumption(AssumptionValidationStatus.Validated, 80m, assumptionId)]);
        var again = ThesisHealthCalculator.Compute([MakeAssumption(AssumptionValidationStatus.Validated, 80m, assumptionId)]);
        var changed = ThesisHealthCalculator.Compute(
            [MakeAssumption(AssumptionValidationStatus.Contradicted, 80m, assumptionId)]);

        Assert.Equal(first.EvidenceFingerprint, again.EvidenceFingerprint);
        Assert.NotEqual(first.EvidenceFingerprint, changed.EvidenceFingerprint);
        Assert.Equal(64, first.EvidenceFingerprint.Length);
    }

    private static Assumption MakeAssumption(string status, decimal confidence, Guid? assumptionId = null) =>
        new()
        {
            AssumptionId = assumptionId ?? Guid.NewGuid(),
            Statement = "Enterprise AI adoption sustains accelerated computing demand.",
            ValidationStatus = status,
            ConfidenceScore = confidence,
        };
}

