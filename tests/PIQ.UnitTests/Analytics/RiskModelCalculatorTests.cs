using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0141</c>, <c>WI-0142</c> and <c>DEC-111</c> … <c>DEC-113</c>: the fit is the platform's own closed-form ridge
/// arithmetic, the hold-out starts strictly after every training row's outcome ends, the error is stated beside the
/// estimate, and a record too thin to fit is a named absence rather than a model with a small sample.
/// </summary>
public sealed class RiskModelCalculatorTests
{
    [Fact]
    public void AFitRecoversARelationshipTheRecordedRowsAlreadyContain()
    {
        // The target is a fixed function of the first feature, so a correct fit must find it: the hold-out error falls to
        // well under a volatility point and the baseline (always predicting the training mean) is left far behind.
        var set = Set(Rows(40, index => 2m * (index % 7) + 1m));
        var evaluation = RiskModelCalculator.Evaluate(set, lambda: 0.0001m);

        Assert.True(evaluation.IsAssessable);
        Assert.Null(evaluation.Reason);
        Assert.NotNull(evaluation.Fit);
        Assert.NotNull(evaluation.Split);
        Assert.NotNull(evaluation.HoldOutMeanAbsoluteError);
        Assert.True(evaluation.HoldOutMeanAbsoluteError < 0.5m, $"hold-out MAE {evaluation.HoldOutMeanAbsoluteError}");
        Assert.True(evaluation.BaselineMeanAbsoluteError > evaluation.HoldOutMeanAbsoluteError);
        Assert.True(evaluation.HoldOutRootMeanSquaredError >= evaluation.HoldOutMeanAbsoluteError);
        Assert.Equal(64, evaluation.EvidenceFingerprint.Length);
    }

    [Fact]
    public void TheHoldOutStartsAfterEveryTrainingRowsOutcomeEndsAndTheOverlapIsEmbargoed()
    {
        var evaluation = RiskModelCalculator.Evaluate(Set(Rows(40, index => (index % 9) + 2m)));

        var split = Assert.IsType<ModelSplit>(evaluation.Split);

        Assert.True(split.TrainingRows >= RiskModelCalculator.MinimumTrainingRows);
        Assert.True(split.HoldOutRows >= RiskModelCalculator.MinimumHoldOutRows);
        Assert.True(split.TrainingEndsBy < split.HoldOutStartsOn);
        Assert.True(split.EmbargoedRows > 0);

        var rows = Set(Rows(40, index => (index % 9) + 2m)).Observations;
        var training = rows.Where(row => row.TargetEnd < split.HoldOutStartsOn).ToArray();
        var holdOut = rows.Where(row => row.TargetStart >= split.HoldOutStartsOn).ToArray();

        Assert.Equal(split.TrainingRows, training.Length);
        Assert.Equal(split.HoldOutRows, holdOut.Length);
        Assert.Equal(rows.Count, training.Length + holdOut.Length + split.EmbargoedRows);
    }

    [Fact]
    public void ARecordTooThinToFitIsANamedAbsenceWithItsCounts()
    {
        var evaluation = RiskModelCalculator.Evaluate(Set(Rows(12, index => (index % 5) + 1m)));

        Assert.False(evaluation.IsAssessable);
        Assert.Null(evaluation.Fit);
        Assert.Null(evaluation.Split);
        Assert.NotNull(evaluation.Reason);
        Assert.Contains("supports 12 window(s)", evaluation.Reason, StringComparison.Ordinal);
        Assert.Contains($"{RiskModelCalculator.MinimumRows}", evaluation.Reason, StringComparison.Ordinal);
        Assert.Empty(evaluation.Buckets);
        Assert.Equal(64, evaluation.EvidenceFingerprint.Length);
    }

    [Fact]
    public void TheSameRowsReproduceTheSameSplitCoefficientsAndFingerprint()
    {
        var set = Set(Rows(40, index => (index % 6) + 1m));

        var first = RiskModelCalculator.Evaluate(set);
        var second = RiskModelCalculator.Evaluate(set);

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
        Assert.Equal(first.Fit!.Coefficients, second.Fit!.Coefficients);
        Assert.Equal(first.Fit!.Fingerprint, second.Fit!.Fingerprint);
    }

    [Fact]
    public void TheHoldOutIsReportedInBandsOrderedByTheModelsOwnEstimate()
    {
        var evaluation = RiskModelCalculator.Evaluate(Set(Rows(40, index => (index % 11) + 1m)));

        Assert.NotEmpty(evaluation.Buckets);
        Assert.Equal(evaluation.Buckets.Sum(bucket => bucket.Rows), evaluation.Split!.HoldOutRows);

        var means = evaluation.Buckets.Select(bucket => bucket.MeanPredicted).ToArray();
        Assert.Equal(means.OrderBy(mean => mean).ToArray(), means);
    }

    [Fact]
    public void AFitWithNoRowsAndANegativePenaltyAreRefused()
    {
        Assert.Throws<ArgumentException>(() => RidgeRegression.Fit([], []));

        var rows = Rows(30, index => (index % 5) + 1m);
        Assert.Throws<ArgumentException>(() => RidgeRegression.Fit(
            rows.Select(row => row.Features).ToArray(),
            rows.Select(row => row.ForwardVolatilityPercent).ToArray(),
            lambda: -1m));
    }

    [Fact]
    public void AConstantFeatureIsStandardisedThroughTheFloorRatherThanDividingByZero()
    {
        var features = Enumerable.Range(0, 20)
            .Select(index => (IReadOnlyList<decimal>)[5m, (decimal)(index % 4), 1m])
            .ToArray();

        var targets = features.Select((row, index) => row[1] * 2m + index * 0.1m).ToArray();
        var fit = RidgeRegression.Fit(features, targets);

        Assert.Equal(RidgeRegression.ScaleFloor, fit.FeatureScales[0]);
        Assert.Equal(0m, fit.Coefficients[0]);
        Assert.True(fit.Predict([5m, 2m, 1m]) > 0m);
    }

    private static IReadOnlyList<ModelObservation> Rows(int count, Func<int, decimal> target)
    {
        var first = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var opportunity = Guid.NewGuid();
        var rows = new ModelObservation[count];

        for (var index = 0; index < count; index++)
        {
            var windowEnd = first.AddDays(index);
            rows[index] = new ModelObservation(
                opportunity,
                "FIXTURE",
                windowEnd.AddDays(-4),
                windowEnd,
                windowEnd.AddDays(1),
                windowEnd.AddDays(3),
                TrailingVolatilityPercent: (index % 7) + 1m,
                TrailingDrawdownPercent: (index % 5) * 0.5m,
                TrailingMomentumPercent: (index % 4) - 1.5m,
                ForwardVolatilityPercent: target(index));
        }

        return rows;
    }

    private static ModelTrainingSet Set(IReadOnlyList<ModelObservation> rows) =>
        new(
            rows,
            new TrainingSetCoverage(
                Members: 1,
                MembersWithWindows: 1,
                Observations: rows.Count,
                FirstWindowStart: rows[0].WindowStart,
                LastWindowEnd: rows[^1].WindowEnd,
                WindowSessions: 5,
                HorizonSessions: 3,
                Absences: []));
}
