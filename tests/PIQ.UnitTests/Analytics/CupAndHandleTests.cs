using System.Reflection;
using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.9</c> (<c>WI-0257</c>, <c>WI-0258</c>, <c>DEC-187</c>): the rule set's attributed tolerances, the four states of
/// the cup-and-handle detector over a hand-built series, the first condition that failed, the target's identity, the stop's band
/// and the structural boundary that keeps the pattern out of the valuation.
/// </summary>
/// <remarks>
/// The series is built by hand: a left rim at <b>100</b>, a rounded bottom at <b>88</b> (depth <b>12</b>), a right rim at
/// <b>100</b>, a handle retracing to <b>94.5</b> on declining volume and a clearing close at <b>101</b> on three times the
/// average volume. Every number the tests assert is one of those.
/// </remarks>
public sealed class CupAndHandleTests
{
    [Fact]
    public void TheDefaultRuleSetAttributesEveryTolerance()
    {
        var rules = CupAndHandleRuleSet.CreateDefault();

        Assert.Equal("cup-and-handle", rules.Identity);
        Assert.Equal(1, rules.Version);
        Assert.Equal(64, rules.Fingerprint.Length);
        Assert.Equal(16, rules.Tolerances.Count);
        Assert.All(rules.Tolerances, tolerance =>
            Assert.Contains(tolerance.Source, new[] { "document", "platform" }));

        // The document's four numbers, exactly as PIQ 09 §3.5 states them.
        Assert.Equal(0.33m, rules.Value(CupAndHandleRuleSet.HandleRetracementLow));
        Assert.Equal(0.50m, rules.Value(CupAndHandleRuleSet.HandleRetracementHigh));
        Assert.Equal(1.40m, rules.Value(CupAndHandleRuleSet.BreakoutVolumeRatio));
        Assert.Equal(0.05m, rules.Value(CupAndHandleRuleSet.StopDistanceLow));
        Assert.Equal(0.08m, rules.Value(CupAndHandleRuleSet.StopDistanceHigh));
        Assert.All(
            new[]
            {
                CupAndHandleRuleSet.HandleRetracementLow,
                CupAndHandleRuleSet.HandleRetracementHigh,
                CupAndHandleRuleSet.BreakoutVolumeRatio,
                CupAndHandleRuleSet.StopDistanceLow,
                CupAndHandleRuleSet.StopDistanceHigh,
            },
            name => Assert.Equal("document", rules.Tolerances.Single(tolerance => tolerance.Name == name).Source));

        // Everything the document leaves open is the platform's, and says so.
        Assert.Equal("platform", rules.Tolerances.Single(tolerance => tolerance.Name == CupAndHandleRuleSet.UShapeProximity).Source);
    }

    [Fact]
    public void AnOverrideIsANewRuleSetAndTheAnswerNamesTheValueItUsed()
    {
        var rules = CupAndHandleRuleSet.CreateDefault();
        var overridden = rules.With(CupAndHandleRuleSet.MinimumCupDepth, 0.20m);

        Assert.NotEqual(rules.Fingerprint, overridden.Fingerprint);
        Assert.Equal(0.20m, overridden.Value(CupAndHandleRuleSet.MinimumCupDepth));
        Assert.Equal(0.08m, rules.Value(CupAndHandleRuleSet.MinimumCupDepth));

        var model = CupAndHandleDetector.Compute(Series(), overridden);

        Assert.Equal(overridden.Fingerprint, model.RuleSetFingerprint);
        Assert.Contains(model.Tolerances, tolerance =>
            tolerance.Name == CupAndHandleRuleSet.MinimumCupDepth && tolerance.Value == 0.20m);
    }

    [Fact]
    public void AClearedPivotIsTheClearedStateAndItsTargetIsPivotPlusDepth()
    {
        var model = CupAndHandleDetector.Compute(Series(), CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.PivotCleared, model.State);
        Assert.True(model.IsPattern);
        Assert.Null(model.FailedCondition);
        Assert.Null(model.Absence);

        var geometry = model.Geometry!;
        Assert.Equal(100m, geometry.Pivot);
        Assert.Equal(88m, geometry.Bottom);
        Assert.Equal(12m, geometry.Depth);
        Assert.Equal(36, geometry.CupSessions);
        Assert.Equal(6, geometry.UShapeSessions);
        Assert.True(geometry.PivotCleared);

        // The target is pivot + depth, exactly — not a modelled price.
        Assert.Equal(112m, model.Projections!.Target);
        Assert.Equal(geometry.Pivot + geometry.Depth, model.Projections.Target);

        // The stop is (pivot − handle low) ÷ pivot = (100 − 94.5) ÷ 100 = 0.055 — inside the document's 5–8% band.
        Assert.Equal(0.055m, model.Projections.StopDistance);
        Assert.True(model.Projections.StopInBand);
        Assert.Contains("inside the document's 5–8% band", model.Projections.Statement, StringComparison.Ordinal);
        Assert.Contains("not an instruction", model.Projections.Statement, StringComparison.Ordinal);
        Assert.Equal(64, model.BarsFingerprint.Length);
    }

    [Fact]
    public void AHandleWithoutAClearingCloseIsHandleForming()
    {
        var bars = Series();
        bars[47] = bars[47] with { Close = 99m };

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.HandleForming, model.State);
        Assert.Null(model.FailedCondition);
        Assert.False(model.Geometry!.PivotCleared);
        Assert.Equal(94.5m, model.Geometry.HandleLow);
        Assert.Equal(0.4583m, model.Geometry.HandleRetracement);
    }

    [Fact]
    public void WithoutAHandleTheCupIsForming()
    {
        var bars = Series().Take(41).ToArray();

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.CupForming, model.State);
        Assert.Null(model.FailedCondition);
        Assert.Null(model.Geometry!.HandleLow);
        Assert.Equal(100m, model.Geometry.Pivot);
    }

    [Fact]
    public void AVShapedBaseNamesTheUShape()
    {
        var bars = Series();

        for (var index = 20; index <= 25; index++)
        {
            bars[index] = bars[index] with { Low = index == 22 ? 88m : 95m };
        }

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.NotAPattern, model.State);
        Assert.Equal("uShape", model.FailedCondition);
        Assert.Contains("spike", model.Absence!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Only 1 session", model.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void AHandleRetracingSixtyPercentNamesTheRetracement()
    {
        var bars = Series();

        for (var index = 41; index <= 46; index++)
        {
            bars[index] = bars[index] with { Low = 92.8m };
        }

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.NotAPattern, model.State);
        Assert.Equal("handleRetracement", model.FailedCondition);
        Assert.Contains("retraces 0.6", model.Absence!, StringComparison.Ordinal);
        Assert.Contains("outside the document's band", model.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void ARisingHandleVolumeNamesTheVolumeCondition()
    {
        var bars = Series();

        for (var index = 41; index <= 46; index++)
        {
            bars[index] = bars[index] with { Volume = 1_500_000m };
        }

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(CupAndHandleStates.NotAPattern, model.State);
        Assert.Equal("handleVolume", model.FailedCondition);
        Assert.Contains("not declining", model.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void ADepthBelowTheFloorNamesTheDepth()
    {
        var bars = Series();

        for (var index = 20; index <= 25; index++)
        {
            bars[index] = bars[index] with { Low = 96m };
        }

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal("depth", model.FailedCondition);
    }

    [Fact]
    public void ARimThatDoesNotRecoverNamesTheSymmetry()
    {
        var bars = Series();
        bars[40] = bars[40] with { High = 110m };

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal("rimSymmetry", model.FailedCondition);
    }

    [Fact]
    public void ASeriesWithoutAPriorUptrendNamesIt()
    {
        var bars = Series();
        bars[0] = bars[0] with { Low = 99m };

        var model = CupAndHandleDetector.Compute(bars, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal("priorUptrend", model.FailedCondition);
    }

    [Fact]
    public void AWindowTooShortToMeasureIsANamedAbsenceAndNotNotAPattern()
    {
        var model = CupAndHandleDetector.Compute(
            Series().Take(20).ToArray(),
            CupAndHandleRuleSet.CreateDefault());

        // NotAPattern is the shape's own verdict; a window that cannot be measured is not a verdict at all.
        Assert.NotNull(model.Absence);
        Assert.Contains("at least 40", model.Absence!, StringComparison.Ordinal);
        Assert.Contains("absence, not a verdict", model.Absence!, StringComparison.Ordinal);
        Assert.Null(model.Geometry);
        Assert.Null(model.Projections);
    }

    [Fact]
    public void AStopInsideTheDocumentBandSaysItIsInBand()
    {
        // (100 − 93.2) ÷ 100 = 0.068: inside 5–8%.
        var projections = CupAndHandleDetector.ComputeProjections(100m, 12m, 93.2m, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(112m, projections.Target);
        Assert.Equal(0.068m, projections.StopDistance);
        Assert.True(projections.StopInBand);
        Assert.Contains("inside the document's 5–8% band", projections.Statement, StringComparison.Ordinal);
    }

    [Fact]
    public void AStopOutsideTheBandIsReportedRatherThanAdjusted()
    {
        var projections = CupAndHandleDetector.ComputeProjections(100m, 12m, 90m, CupAndHandleRuleSet.CreateDefault());

        Assert.Equal(0.1m, projections.StopDistance);
        Assert.False(projections.StopInBand);
        Assert.Contains("reported as out of band rather than adjusted", projections.Statement, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBoundaryIsStructuralAndNotAComment()
    {
        // The valuation's inputs cannot carry a pattern: no property of either record is a cup-and-handle type.
        foreach (var type in new[] { typeof(ValuationMethodInputs), typeof(ValuationAggregates) })
        {
            Assert.DoesNotContain(
                type.GetProperties(BindingFlags.Public | BindingFlags.Instance),
                property => property.PropertyType.Namespace == typeof(CupAndHandleDetector).Namespace &&
                            property.PropertyType.Name.StartsWith("CupAndHandle", StringComparison.Ordinal));
        }

        // And no calculator takes or returns one: the composite's arithmetic has no door for a shape.
        foreach (var calculator in new[]
                 {
                     typeof(ValuationSpectrumCalculator),
                     typeof(ValuationMaximumPriceCalculator),
                     typeof(DiscountedCashFlowCalculator),
                     typeof(PeerMultiplesCalculator),
                     typeof(DividendDiscountCalculator),
                     typeof(AssetFloorCalculator),
                 })
        {
            foreach (var method in calculator.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                var types = method.GetParameters().Select(parameter => parameter.ParameterType)
                    .Append(method.ReturnType);

                Assert.DoesNotContain(types, type =>
                    type.Name.StartsWith("CupAndHandle", StringComparison.Ordinal));
            }
        }
    }

    /// <summary>
    /// The hand-built series: a left rim at 100, a rounded bottom at 88, a right rim at 100, a handle to 94.5 on declining
    /// volume and a clearing close at 101 on three times the average.
    /// </summary>
    private static CupAndHandleBar[] Series()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var bars = new CupAndHandleBar[48];

        for (var index = 0; index < bars.Length; index++)
        {
            bars[index] = new(start.AddDays(index), 96m, 95m, 95.5m, 1_000_000m);
        }

        bars[0] = new(start, 96m, 85m, 95m, 1_000_000m);
        bars[4] = new(start.AddDays(4), 100m, 96m, 99m, 1_000_000m);

        for (var index = 20; index <= 25; index++)
        {
            bars[index] = new(start.AddDays(index), 90m, 88m + ((index - 20) * 0.3m), 89m, 1_000_000m);
        }

        bars[40] = new(start.AddDays(40), 100m, 96m, 99m, 1_000_000m);

        for (var index = 41; index <= 46; index++)
        {
            bars[index] = new(start.AddDays(index), 97m, 94.5m, 96m, 600_000m);
        }

        bars[47] = new(start.AddDays(47), 100m, 96m, 101m, 3_000_000m);

        return bars;
    }
}
