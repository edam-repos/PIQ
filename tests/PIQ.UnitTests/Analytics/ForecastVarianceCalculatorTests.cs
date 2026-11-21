using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins WI-0034: the forecast is judged by the variance the platform recorded, the signed bias is separated from the
/// absolute miss, an expectation that has no outcome is not a miss, and the confidence the record would support next time
/// is a proposal — the calculator writes nothing.
/// </summary>
public sealed class ForecastVarianceCalculatorTests
{
    [Fact]
    public void WithoutAnyExpectation_TheForecastCannotBeJudged()
    {
        var analysis = ForecastVarianceCalculator.Analyse([], 70m);

        Assert.False(analysis.IsAssessable);
        Assert.Equal(0, analysis.ExpectedCount);
        Assert.Null(analysis.RealisedAccuracyPercent);
        Assert.Null(analysis.SuggestedConfidence);
        Assert.Equal(ForecastVarianceCalculator.NotAssessable, analysis.Verdict);
        Assert.Contains("no expectation has been recorded", analysis.Rationale, StringComparison.Ordinal);
        Assert.Empty(analysis.Evidence);
    }

    [Fact]
    public void WithOnlyOpenExpectations_NothingHasHappenedToCompareAgainst()
    {
        var analysis = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 110m, actual: 0m, variance: 0m, status: "Open")],
            70m);

        Assert.False(analysis.IsAssessable);
        Assert.Equal(1, analysis.ExpectedCount);
        Assert.Equal(0, analysis.ResolvedCount);
        Assert.Contains("none has an outcome yet", analysis.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void AResolvedExpectationIsJudgedByTheVarianceThePlatformRecorded()
    {
        // 110 expected, 104 realised, variance −6 as WI-0089 wrote it: a 5.45 % miss, so 94.55 % accurate.
        var analysis = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 110m, actual: 104m, variance: -6m, status: "Missed")],
            94.55m);

        Assert.True(analysis.IsAssessable);
        Assert.Equal(1, analysis.MeasuredCount);
        Assert.Equal(5.45m, analysis.MeanAbsoluteErrorPercent);
        Assert.Equal(-5.45m, analysis.MeanVariancePercent);
        Assert.Equal(5.45m, analysis.WorstMissPercent);
        Assert.Equal(94.55m, analysis.RealisedAccuracyPercent);
        Assert.Equal(94.55m, analysis.SuggestedConfidence);
        Assert.Equal(0m, analysis.CalibrationGapPoints);
        Assert.Equal(ForecastVarianceCalculator.Calibrated, analysis.Verdict);
        Assert.Equal(4, analysis.Evidence.Count);
    }

    [Fact]
    public void TheSignedBiasSeparatesDirectionFromAccuracy()
    {
        // One measure came in six above its expectation and another six below: the misses add up, the bias cancels.
        var analysis = ForecastVarianceCalculator.Analyse(
            [
                Expectation("Revenue", 110m, actual: 116m, variance: 6m, status: "Exceeded"),
                Expectation("Cost", 110m, actual: 104m, variance: -6m, status: "Missed"),
            ],
            predictedConfidence: null);

        Assert.True(analysis.IsAssessable);
        Assert.Equal(2, analysis.MeasuredCount);
        Assert.Equal(5.45m, analysis.MeanAbsoluteErrorPercent);
        Assert.Equal(0m, analysis.MeanVariancePercent);
        Assert.Equal(94.55m, analysis.RealisedAccuracyPercent);
        Assert.Null(analysis.CalibrationGapPoints);
        Assert.Equal(ForecastVarianceCalculator.Uncalibrated, analysis.Verdict);
    }

    [Fact]
    public void AZeroExpectationIsResolvedButCarriesNoPercentage()
    {
        var analysis = ForecastVarianceCalculator.Analyse(
            [
                Expectation("Dividend", 0m, actual: 4m, variance: 4m, status: "Exceeded"),
                Expectation("Revenue", 100m, actual: 95m, variance: -5m, status: "Missed"),
            ],
            90m);

        Assert.True(analysis.IsAssessable);
        Assert.Equal(2, analysis.ResolvedCount);
        Assert.Equal(1, analysis.MeasuredCount);
        Assert.Equal(5m, analysis.MeanAbsoluteErrorPercent);
        Assert.Equal(95m, analysis.RealisedAccuracyPercent);
    }

    [Fact]
    public void OnlyZeroExpectations_LeavesNothingToMeasure()
    {
        var analysis = ForecastVarianceCalculator.Analyse(
            [Expectation("Dividend", 0m, actual: 4m, variance: 4m, status: "Exceeded")],
            predictedConfidence: null);

        Assert.False(analysis.IsAssessable);
        Assert.Equal(1, analysis.ResolvedCount);
        Assert.Contains("expected zero", analysis.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void AStatedConfidenceAboveTheRealisedAccuracyIsOverConfidence()
    {
        // A 40 % miss leaves realised accuracy at 60 while the composite stated 90: thirty points of over-confidence.
        var analysis = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 100m, actual: 140m, variance: 40m, status: "Exceeded")],
            90m);

        Assert.Equal(40m, analysis.MeanAbsoluteErrorPercent);
        Assert.Equal(60m, analysis.RealisedAccuracyPercent);
        Assert.Equal(30m, analysis.CalibrationGapPoints);
        Assert.Equal(ForecastVarianceCalculator.OverConfident, analysis.Verdict);
        Assert.Equal(60m, analysis.SuggestedConfidence);
        Assert.Contains("30 points away", analysis.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void AStatedConfidenceBelowTheRealisedAccuracyIsUnderConfidence()
    {
        var analysis = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 100m, actual: 100m, variance: 0m, status: "Realized")],
            40m);

        Assert.Equal(100m, analysis.RealisedAccuracyPercent);
        Assert.Equal(-60m, analysis.CalibrationGapPoints);
        Assert.Equal(ForecastVarianceCalculator.UnderConfident, analysis.Verdict);
    }

    [Fact]
    public void TheFingerprintCoversTheExpectationsAndNotTheMomentTheyWereRead()
    {
        var first = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 110m, actual: 104m, variance: -6m, status: "Missed")],
            90m);

        var repeat = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 110m, actual: 104m, variance: -6m, status: "Missed")],
            90m);

        var moved = ForecastVarianceCalculator.Analyse(
            [Expectation("Revenue", 110m, actual: 100m, variance: -10m, status: "Missed")],
            90m);

        Assert.Equal(first.EvidenceFingerprint, repeat.EvidenceFingerprint);
        Assert.NotEqual(first.EvidenceFingerprint, moved.EvidenceFingerprint);
        Assert.Equal(64, first.EvidenceFingerprint.Length);
    }

    [Fact]
    public void TheAnalysisReadsTheRecordedExpectationsAndChangesNoneOfThem()
    {
        var recorded = Expectation("Revenue", 110m, actual: 104m, variance: -6m, status: "Missed");

        var analysis = ForecastVarianceCalculator.Analyse([recorded], 70m);

        Assert.True(analysis.IsAssessable);

        // It judges the row; it does not rewrite it. Applying a suggestion is a new recorded fact (DEC-060).
        Assert.Equal(110m, recorded.ExpectedValue);
        Assert.Equal(104m, recorded.ActualValue);
        Assert.Equal(-6m, recorded.Variance);
        Assert.Equal("Missed", recorded.Status);
    }

    private static ExpectationRecord Expectation(
        string type,
        decimal expected,
        decimal actual,
        decimal variance,
        string status) =>
        new()
        {
            CreatedDate = new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc),
            ExpectationType = type,
            ExpectedValue = expected,
            ActualValue = actual,
            Variance = variance,
            Status = status,
        };
}
